namespace Ordering.Domain.ValueObjects;

public record Payment(
    string? CardName,
    string CardNumber,
    string Expiration,
    string? CVV,
    int PaymentMethod)
{
    public static Payment Of(
        string? cardName,
        string cardNumber,
        string expiration,
        string? cvv,
        int paymentMethod) =>
        new(cardName, cardNumber, expiration, cvv, paymentMethod);
}
