using BuildingBlocks.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Payment.API.Data;
using Payment.API.Models;

namespace Payment.API.Services;

public interface IPaymentCompletionService
{
    Task<bool> MarkSucceededAsync(
        PaymentTransaction payment,
        string? receiptNumber,
        CancellationToken cancellationToken);

    Task<bool> MarkFailedAsync(
        PaymentTransaction payment,
        string? reason,
        CancellationToken cancellationToken);
}

public sealed class PaymentCompletionService(
    PaymentDbContext dbContext,
    IPublishEndpoint publishEndpoint,
    ILogger<PaymentCompletionService> logger) : IPaymentCompletionService
{
    public async Task<bool> MarkSucceededAsync(
        PaymentTransaction payment,
        string? receiptNumber,
        CancellationToken cancellationToken)
    {
        if (payment.Status == PaymentTransactionStatus.Succeeded)
            return false;

        var now = DateTime.UtcNow;

        payment.Status = PaymentTransactionStatus.Succeeded;
        payment.ReceiptNumber = receiptNumber ?? payment.ReceiptNumber;
        payment.FailureReason = null;
        payment.CompletedAtUtc = now;
        payment.UpdatedAtUtc = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(new PaymentSucceededIntegrationEvent
        {
            PaymentId = payment.Id,
            OrderId = payment.OrderId,
            Provider = payment.Provider.ToString(),
            ProviderReference = payment.ReceiptNumber
                ?? payment.ProviderReference
                ?? payment.Id.ToString("N"),
            ReceiptNumber = payment.ReceiptNumber,
            Amount = payment.Amount,
            Currency = payment.Currency
        }, cancellationToken);

        logger.LogInformation(
            "Payment {PaymentId} for order {OrderId} succeeded with reference {Reference}",
            payment.Id,
            payment.OrderId,
            payment.ReceiptNumber ?? payment.ProviderReference);

        return true;
    }

    public async Task<bool> MarkFailedAsync(
        PaymentTransaction payment,
        string? reason,
        CancellationToken cancellationToken)
    {
        if (payment.Status is PaymentTransactionStatus.Succeeded
            or PaymentTransactionStatus.Failed
            or PaymentTransactionStatus.Cancelled)
        {
            return false;
        }

        var now = DateTime.UtcNow;

        payment.Status = PaymentTransactionStatus.Failed;
        payment.FailureReason = string.IsNullOrWhiteSpace(reason) ? "Payment failed." : reason;
        payment.CompletedAtUtc = now;
        payment.UpdatedAtUtc = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(new PaymentFailedIntegrationEvent
        {
            PaymentId = payment.Id,
            OrderId = payment.OrderId,
            Provider = payment.Provider.ToString(),
            ProviderReference = payment.ProviderReference,
            FailureReason = payment.FailureReason,
            Amount = payment.Amount,
            Currency = payment.Currency
        }, cancellationToken);

        logger.LogInformation(
            "Payment {PaymentId} for order {OrderId} failed: {Reason}",
            payment.Id,
            payment.OrderId,
            payment.FailureReason);

        return true;
    }
}
