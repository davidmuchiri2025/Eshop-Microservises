using Ordering.Domain.ValueObjects;

namespace Ordering.Domain.Models;

public class OrderItem
{
    public OrderId OrderId { get; private set; } = default!;
    public ProductId ProductId { get; private set; } = default!;
    public int Quantity { get; private set; }
    public decimal Price { get; private set; }

    private OrderItem()
    {
    }

    private OrderItem(OrderId orderId, ProductId productId, int quantity, decimal price)
    {
        OrderId = orderId;
        ProductId = productId;
        Quantity = quantity;
        Price = price;
    }

    public static OrderItem Of(OrderId orderId, ProductId productId, int quantity, decimal price) =>
        new(orderId, productId, quantity, price);
}
