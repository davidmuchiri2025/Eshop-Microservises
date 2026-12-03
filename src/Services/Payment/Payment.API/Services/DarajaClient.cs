using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Payment.API.Options;

namespace Payment.API.Services;

public sealed record DarajaStkPushResult(
    bool Success,
    string? MerchantRequestId,
    string? CheckoutRequestId,
    string? ResponseCode,
    string? ResponseDescription,
    string? CustomerMessage,
    string? ErrorMessage);

public sealed record DarajaQueryResult(
    bool QueryProcessed,
    string? ResultCode,
    string? ResultDescription,
    string? ErrorMessage);

public interface IDarajaClient
{
    Task<DarajaStkPushResult> StkPushAsync(
        string phoneNumber,
        decimal amount,
        string accountReference,
        string description,
        CancellationToken cancellationToken);

    Task<DarajaQueryResult> QueryAsync(
        string checkoutRequestId,
        CancellationToken cancellationToken);
}

public sealed class DarajaClient(
    HttpClient httpClient,
    IOptions<MpesaOptions> options,
    ILogger<DarajaClient> logger) : IDarajaClient
{
    private static readonly SemaphoreSlim TokenSemaphore = new(1, 1);
    private static string? _cachedAccessToken;
    private static DateTimeOffset _cachedTokenExpiry = DateTimeOffset.MinValue;

    private readonly MpesaOptions _options = options.Value;

    public async Task<DarajaStkPushResult> StkPushAsync(
        string phoneNumber,
        decimal amount,
        string accountReference,
        string description,
        CancellationToken cancellationToken)
    {
        var token = await GetAccessTokenAsync(cancellationToken);
        var timestamp = DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var password = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{_options.BusinessShortCode}{_options.Passkey}{timestamp}"));

        var payload = new Dictionary<string, object>
        {
            ["BusinessShortCode"] = _options.BusinessShortCode,
            ["Password"] = password,
            ["Timestamp"] = timestamp,
            ["TransactionType"] = _options.TransactionType,
            ["Amount"] = (int)decimal.Round(amount, 0, MidpointRounding.AwayFromZero),
            ["PartyA"] = phoneNumber,
            ["PartyB"] = _options.BusinessShortCode,
            ["PhoneNumber"] = phoneNumber,
            ["CallBackURL"] = _options.CallbackUrl,
            ["AccountReference"] = accountReference,
            ["TransactionDesc"] = description
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            BuildUri("/mpesa/stkpush/v1/processrequest"))
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        logger.LogInformation(
            "M-Pesa STK push responded with HTTP {StatusCode} for account {AccountReference}",
            (int)response.StatusCode,
            accountReference);

        if (!TryParseJson(body, out var root))
        {
            return new DarajaStkPushResult(
                false, null, null, null, null, null,
                "M-Pesa returned an unreadable response.");
        }

        var merchantRequestId = GetString(root, "MerchantRequestID");
        var checkoutRequestId = GetString(root, "CheckoutRequestID");
        var responseCode = GetString(root, "ResponseCode");
        var responseDescription = GetString(root, "ResponseDescription");
        var customerMessage = GetString(root, "CustomerMessage");
        var errorMessage = GetString(root, "errorMessage") ?? GetString(root, "ResponseDescription");

        if (response.IsSuccessStatusCode && responseCode == "0")
        {
            return new DarajaStkPushResult(
                true,
                merchantRequestId,
                checkoutRequestId,
                responseCode,
                responseDescription,
                customerMessage,
                null);
        }

        logger.LogWarning(
            "M-Pesa STK push failed: {Body}",
            body.Length > 2000 ? body[..2000] : body);

        return new DarajaStkPushResult(
            false,
            merchantRequestId,
            checkoutRequestId,
            responseCode,
            responseDescription,
            customerMessage,
            errorMessage ?? "M-Pesa rejected the payment request.");
    }

    public async Task<DarajaQueryResult> QueryAsync(
        string checkoutRequestId,
        CancellationToken cancellationToken)
    {
        var token = await GetAccessTokenAsync(cancellationToken);
        var timestamp = DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var password = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{_options.BusinessShortCode}{_options.Passkey}{timestamp}"));

        var payload = new Dictionary<string, object>
        {
            ["BusinessShortCode"] = _options.BusinessShortCode,
            ["Password"] = password,
            ["Timestamp"] = timestamp,
            ["CheckoutRequestID"] = checkoutRequestId
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            BuildUri("/mpesa/stkpushquery/v1/query"))
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!TryParseJson(body, out var root))
        {
            return new DarajaQueryResult(false, null, null, "M-Pesa returned an unreadable response.");
        }

        // Some responses wrap the result in Body.stkCallback.
        if (root.TryGetProperty("Body", out var bodyElement)
            && bodyElement.TryGetProperty("stkCallback", out var callback))
        {
            root = callback;
        }

        var resultCode = GetString(root, "ResultCode");
        var resultDescription = GetString(root, "ResultDesc")
            ?? GetString(root, "ResponseDescription");
        var errorMessage = GetString(root, "errorMessage");

        if (!response.IsSuccessStatusCode)
        {
            // A 500 from the query endpoint usually means the transaction is still being processed.
            return new DarajaQueryResult(
                false,
                resultCode,
                resultDescription,
                errorMessage ?? resultDescription ?? "M-Pesa status is not available yet.");
        }

        return new DarajaQueryResult(
            true,
            resultCode,
            resultDescription,
            errorMessage);
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_cachedAccessToken)
            && _cachedTokenExpiry > DateTimeOffset.UtcNow.AddMinutes(1))
        {
            return _cachedAccessToken;
        }

        await TokenSemaphore.WaitAsync(cancellationToken);
        try
        {
            if (!string.IsNullOrWhiteSpace(_cachedAccessToken)
                && _cachedTokenExpiry > DateTimeOffset.UtcNow.AddMinutes(1))
            {
                return _cachedAccessToken;
            }

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                BuildUri("/oauth/v1/generate?grant_type=client_credentials"));

            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{_options.ConsumerKey}:{_options.ConsumerSecret}"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

            using var response = await httpClient.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogError(
                    "M-Pesa OAuth failed with HTTP {StatusCode}: {Body}",
                    (int)response.StatusCode,
                    body.Length > 1000 ? body[..1000] : body);

                throw new InvalidOperationException(
                    "Could not authenticate with M-Pesa. Check the Daraja credentials.");
            }

            if (!TryParseJson(body, out var root))
                throw new InvalidOperationException("M-Pesa returned an unreadable OAuth response.");

            var token = GetString(root, "access_token");
            if (string.IsNullOrWhiteSpace(token))
                throw new InvalidOperationException("M-Pesa OAuth response did not contain an access token.");

            var expiresIn = 3599;
            if (root.TryGetProperty("expires_in", out var expiresElement))
            {
                if (expiresElement.ValueKind == JsonValueKind.Number
                    && expiresElement.TryGetInt32(out var seconds))
                {
                    expiresIn = seconds;
                }
                else if (int.TryParse(GetString(root, "expires_in"), out var parsedSeconds))
                {
                    expiresIn = parsedSeconds;
                }
            }

            _cachedAccessToken = token;
            _cachedTokenExpiry = DateTimeOffset.UtcNow.AddSeconds(Math.Max(60, expiresIn - 60));

            return token;
        }
        finally
        {
            TokenSemaphore.Release();
        }
    }

    private Uri BuildUri(string relativePath) =>
        new($"{_options.BaseUrl.TrimEnd('/')}{relativePath}");

    private static bool TryParseJson(string body, out JsonElement root)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            root = document.RootElement.Clone();
            return true;
        }
        catch (JsonException)
        {
            root = default;
            return false;
        }
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
            return null;

        return property.ValueKind switch
        {
            JsonValueKind.String => property.GetString(),
            JsonValueKind.Number => property.GetRawText(),
            JsonValueKind.True => bool.TrueString,
            JsonValueKind.False => bool.FalseString,
            _ => null
        };
    }
}
