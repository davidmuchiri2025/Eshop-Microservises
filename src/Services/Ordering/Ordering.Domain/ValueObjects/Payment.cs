using Ordering.Domain.Enums;

namespace Ordering.Domain.ValueObjects;

public record Payment(
    int PaymentMethod,
    decimal Amount,
    string Currency,
    PaymentStatus Status,
    string? ProviderReference)
{
    public static Payment Of(
        int paymentMethod,
        decimal amount,
        string currency = "KES",
        PaymentStatus status = PaymentStatus.Pending,
        string? providerReference = null) =>
        new(paymentMethod, amount, string.IsNullOrWhiteSpace(currency) ? "KES" : currency, status, providerReference);
}
