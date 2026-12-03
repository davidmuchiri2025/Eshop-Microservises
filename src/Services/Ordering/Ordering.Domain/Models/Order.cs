using MediatR;
using Ordering.Domain.Enums;

using Ordering.Domain.Events;
using Ordering.Domain.ValueObjects;

namespace Ordering.Domain.Models;

public class Order
{
    public OrderId Id { get; private set; } = default!;
    public CustomerId CustomerId { get; private set; } = default!;
    public OrderName OrderName { get; private set; } = default!;
    public Address ShippingAddress { get; private set; } = default!;
    public Address BillingAddress { get; private set; } = default!;
    public Payment Payment { get; private set; } = default!;
    public OrderStatus Status { get; private set; } = OrderStatus.AwaitingPayment;
    public List<OrderItem> OrderItems { get; private set; } = [];

    public List<INotification> DomainEvents { get; } = [];

    private Order()
    {
    }

    private Order(
        OrderId id,
        CustomerId customerId,
        OrderName orderName,
        Address shippingAddress,
        Address billingAddress,
        Payment payment)
    {
        Id = id;
        CustomerId = customerId;
        OrderName = orderName;
        ShippingAddress = shippingAddress;
        BillingAddress = billingAddress;
        Payment = payment;
        Status = OrderStatus.AwaitingPayment;

        AddDomainEvent(new OrderCreatedEvent(this));
    }

    public static Order Create(
        OrderId id,
        CustomerId customerId,
        OrderName orderName,
        Address shippingAddress,
        Address billingAddress,
        Payment payment) =>
        new(id, customerId, orderName, shippingAddress, billingAddress, payment);

    public void Update(
        OrderName orderName,
        Address shippingAddress,
        Address billingAddress,
        Payment payment,
        OrderStatus status)
    {
        OrderName = orderName;
        ShippingAddress = shippingAddress;
        BillingAddress = billingAddress;
        Payment = payment;
        Status = status;

        AddDomainEvent(new OrderUpdatedEvent(this));
    }

    public void MarkPaid(string providerReference)
    {
        Payment = Payment with
        {
            Status = PaymentStatus.Paid,
            ProviderReference = providerReference
        };
        Status = OrderStatus.Paid;

        AddDomainEvent(new OrderUpdatedEvent(this));
    }

    public void MarkPaymentFailed(string? reason)
    {
        Payment = Payment with { Status = PaymentStatus.Failed };
        Status = OrderStatus.PaymentFailed;

        AddDomainEvent(new OrderUpdatedEvent(this));
    }

    public void Add(ProductId productId, int quantity, decimal price)
    {
        OrderItems.Add(OrderItem.Of(Id, productId, quantity, price));
    }

    public void Remove(ProductId productId)
    {
        var item = OrderItems.FirstOrDefault(x => x.ProductId == productId);
        if (item is not null)
            OrderItems.Remove(item);
    }

    public void AddDomainEvent(INotification domainEvent) => DomainEvents.Add(domainEvent);

    public void ClearDomainEvents() => DomainEvents.Clear();
}
