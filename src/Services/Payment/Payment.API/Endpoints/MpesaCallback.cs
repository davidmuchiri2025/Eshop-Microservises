using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Payment.API.Data;
using Payment.API.Models;
using Payment.API.Options;
using Payment.API.Services;

namespace Payment.API.Endpoints;

public sealed class MpesaCallback : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/payments/mpesa/callback", async Task<IResult> (
            HttpContext httpContext,
            PaymentDbContext dbContext,
            IPaymentCompletionService completionService,
            IOptions<MpesaOptions> mpesaOptions,
            ILogger<MpesaCallback> logger) =>
        {
            var mpesa = mpesaOptions.Value;

            if (!string.IsNullOrWhiteSpace(mpesa.CallbackSecret)
                && !string.Equals(
                    httpContext.Request.Query["secret"].ToString(),
                    mpesa.CallbackSecret,
                    StringComparison.Ordinal))
            {
                logger.LogWarning("Rejected M-Pesa callback with an invalid secret.");
                return Results.Unauthorized();
            }

            string payload;
            using (var reader = new StreamReader(httpContext.Request.Body))
            {
                payload = await reader.ReadToEndAsync(httpContext.RequestAborted);
            }

            var callback = ParseCallback(payload);

            if (callback is null || string.IsNullOrWhiteSpace(callback.CheckoutRequestId))
            {
                logger.LogWarning("Received an unreadable M-Pesa callback: {Payload}", Truncate(payload));
                return Results.Ok(new { ResultCode = 0, ResultDesc = "Accepted" });
            }

            var payment = await dbContext.Payments
                .SingleOrDefaultAsync(
                    candidate => candidate.Provider == PaymentProvider.Mpesa
                        && candidate.ProviderReference == callback.CheckoutRequestId,
                    httpContext.RequestAborted);

            if (payment is null)
            {
                logger.LogWarning(
                    "Received an M-Pesa callback for unknown checkout request {CheckoutRequestId}",
                    callback.CheckoutRequestId);

                return Results.Ok(new { ResultCode = 0, ResultDesc = "Accepted" });
            }

            payment.CallbackPayload = payload;
            payment.UpdatedAtUtc = DateTime.UtcNow;

            if (payment.IsComplete)
            {
                await dbContext.SaveChangesAsync(httpContext.RequestAborted);
                return Results.Ok(new { ResultCode = 0, ResultDesc = "Accepted" });
            }

            if (callback.ResultCode != 0)
            {
                await completionService.MarkFailedAsync(
                    payment,
                    callback.ResultDescription ?? $"M-Pesa result code {callback.ResultCode}.",
                    httpContext.RequestAborted);
            }
            else if (callback.Amount.HasValue
                && decimal.Round(callback.Amount.Value, 2) != decimal.Round(payment.Amount, 2))
            {
                logger.LogError(
                    "M-Pesa amount mismatch for payment {PaymentId}: expected {Expected}, callback reported {Actual}",
                    payment.Id,
                    payment.Amount,
                    callback.Amount.Value);

                await completionService.MarkFailedAsync(
                    payment,
                    "The amount confirmed by M-Pesa did not match the order total.",
                    httpContext.RequestAborted);
            }
            else
            {
                await completionService.MarkSucceededAsync(
                    payment,
                    callback.ReceiptNumber,
                    httpContext.RequestAborted);
            }

            return Results.Ok(new { ResultCode = 0, ResultDesc = "Accepted" });
        })
        .AllowAnonymous()
        .WithName("MpesaCallback")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .WithSummary("Receive an M-Pesa STK Push callback")
        .WithDescription(
            "Safaricom calls this endpoint when the customer completes or cancels the M-Pesa prompt. " +
            "The endpoint is anonymous but can be protected with a callback secret.");
    }

    private static StkCallbackPayload? ParseCallback(string payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload);

            if (!document.RootElement.TryGetProperty("Body", out var body)
                || !body.TryGetProperty("stkCallback", out var callback))
            {
                return null;
            }

            var resultCode = GetInt32(callback, "ResultCode");
            if (resultCode is null)
                return null;

            decimal? amount = null;
            string? receiptNumber = null;
            string? phoneNumber = null;

            if (callback.TryGetProperty("CallbackMetadata", out var metadata)
                && metadata.TryGetProperty("Item", out var items)
                && items.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in items.EnumerateArray())
                {
                    if (!item.TryGetProperty("Name", out var nameElement))
                        continue;

                    var name = nameElement.GetString();
                    if (!item.TryGetProperty("Value", out var value))
                        continue;

                    switch (name)
                    {
                        case "Amount":
                            amount = GetDecimal(value);
                            break;
                        case "MpesaReceiptNumber":
                            receiptNumber = GetString(value);
                            break;
                        case "PhoneNumber":
                            phoneNumber = GetString(value);
                            break;
                    }
                }
            }

            return new StkCallbackPayload(
                GetString(callback, "MerchantRequestID"),
                GetString(callback, "CheckoutRequestID"),
                resultCode.Value,
                GetString(callback, "ResultDesc"),
                amount,
                receiptNumber,
                phoneNumber);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? GetString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var property)
            ? GetString(property)
            : null;

    private static string? GetString(JsonElement element) =>
        element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind.True => bool.TrueString,
            JsonValueKind.False => bool.FalseString,
            _ => null
        };

    private static int? GetInt32(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
            return null;

        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var number))
            return number;

        return int.TryParse(GetString(property), out var parsed) ? parsed : null;
    }

    private static decimal? GetDecimal(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out var number))
            return number;

        return decimal.TryParse(
            GetString(element),
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out var parsed)
            ? parsed
            : null;
    }

    private static string Truncate(string value) =>
        value.Length <= 2000 ? value : value[..2000];

    private sealed record StkCallbackPayload(
        string? MerchantRequestId,
        string? CheckoutRequestId,
        int ResultCode,
        string? ResultDescription,
        decimal? Amount,
        string? ReceiptNumber,
        string? PhoneNumber);
}
