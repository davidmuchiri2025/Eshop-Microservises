namespace Payment.API.Models;

public sealed class PaymentTransaction
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid CustomerId { get; set; }
    public PaymentProvider Provider { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "KES";
    public PaymentTransactionStatus Status { get; set; } = PaymentTransactionStatus.Pending;

    public string? PhoneNumber { get; set; }
    public string? MerchantRequestId { get; set; }
    public string? ProviderReference { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? FailureReason { get; set; }
    public string? CallbackPayload { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }

    public bool IsComplete =>
        Status is PaymentTransactionStatus.Succeeded
            or PaymentTransactionStatus.Failed
            or PaymentTransactionStatus.Cancelled;
}
