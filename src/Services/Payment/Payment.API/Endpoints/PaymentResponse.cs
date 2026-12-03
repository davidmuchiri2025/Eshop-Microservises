using Microsoft.AspNetCore.Http;
using Payment.API.Models;
using Payment.API.Services;

namespace Payment.API.Endpoints;

public sealed record PaymentResponse(
    Guid Id,
    Guid OrderId,
    string Provider,
    decimal Amount,
    string Currency,
    string Status,
    string? PhoneNumber,
    string? ProviderReference,
    string? ReceiptNumber,
    string? FailureReason,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? CompletedAtUtc)
{
    public static PaymentResponse From(PaymentTransaction payment) =>
        new(
            payment.Id,
            payment.OrderId,
            payment.Provider.ToString(),
            payment.Amount,
            payment.Currency,
            payment.Status.ToString(),
            payment.PhoneNumber,
            payment.ProviderReference,
            payment.ReceiptNumber,
            payment.FailureReason,
            payment.CreatedAtUtc,
            payment.UpdatedAtUtc,
            payment.CompletedAtUtc);
}

public static class PaymentEndpointHelpers
{
    public static string? GetBearerToken(HttpContext context)
    {
        var header = context.Request.Headers.Authorization.ToString();

        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return null;

        var token = header["Bearer ".Length..].Trim();
        return string.IsNullOrWhiteSpace(token) ? null : token;
    }

    /// <summary>
    /// M-Pesa callbacks can be delayed or lost. When a payment is still processing
    /// we ask Daraja directly so the order is not stuck pending forever.
    /// </summary>
    public static async Task RefreshFromMpesaAsync(
        PaymentTransaction payment,
        IDarajaClient darajaClient,
        IPaymentCompletionService completionService,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (payment.Provider != PaymentProvider.Mpesa
            || payment.Status != PaymentTransactionStatus.Processing
            || string.IsNullOrWhiteSpace(payment.ProviderReference)
            || payment.CreatedAtUtc > DateTime.UtcNow.AddSeconds(-8))
        {
            return;
        }

        try
        {
            var result = await darajaClient.QueryAsync(payment.ProviderReference, cancellationToken);

            if (!result.QueryProcessed || string.IsNullOrWhiteSpace(result.ResultCode))
                return;

            if (result.ResultCode == "0")
            {
                await completionService.MarkSucceededAsync(
                    payment,
                    payment.ReceiptNumber,
                    cancellationToken);
            }
            else
            {
                await completionService.MarkFailedAsync(
                    payment,
                    result.ResultDescription ?? $"M-Pesa result code {result.ResultCode}.",
                    cancellationToken);
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Could not query M-Pesa status for payment {PaymentId}",
                payment.Id);
        }
    }
}
