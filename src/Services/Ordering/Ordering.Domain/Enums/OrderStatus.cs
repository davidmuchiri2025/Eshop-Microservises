namespace Ordering.Domain.Enums;

public enum OrderStatus
{
    AwaitingPayment = 0,
    Paid = 1,
    Processing = 2,
    Packed = 3,
    Shipped = 4,
    Delivered = 5,
    Cancelled = 6,
    PaymentFailed = 7,
    Refunded = 8,
    Returned = 9
}
