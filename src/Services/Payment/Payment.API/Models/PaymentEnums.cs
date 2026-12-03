namespace Payment.API.Models;

public enum PaymentProvider
{
    Mpesa = 1,
    Card = 2,
    PayPal = 3
}

public enum PaymentTransactionStatus
{
    Pending = 0,
    Processing = 1,
    Succeeded = 2,
    Failed = 3,
    Cancelled = 4
}
