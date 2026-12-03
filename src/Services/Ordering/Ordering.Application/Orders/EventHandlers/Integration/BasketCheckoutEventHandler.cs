using BuildingBlocks.Messaging.Events;
using MassTransit;
using Ordering.Application.Orders.Commands.CreateOrder;

namespace Ordering.Application.Orders.EventHandlers.Integration;

public class BasketCheckoutEventHandler(
    ISender sender,
    ILogger<BasketCheckoutEventHandler> logger)
    : IConsumer<BasketCheckoutEvent>
{
    public async Task Consume(ConsumeContext<BasketCheckoutEvent> context)
    {
        logger.LogInformation(
            "Creating order from basket checkout for customer {CustomerId}",
            context.Message.CustomerId);

        var command = MapToCreateOrderCommand(context.Message);
        await sender.Send(command, context.CancellationToken);
    }

    private static CreateOrderCommand MapToCreateOrderCommand(BasketCheckoutEvent message)
    {
        var shippingAddress = new AddressDto(
            message.FirstName,
            message.LastName,
            message.EmailAddress,
            message.PhoneNumber,
            message.AddressLine,
            message.City,
            message.County,
            message.Country,
            message.PostalCode);

        var payment = new PaymentDto(
            message.PaymentMethod,
            message.TotalPrice,
            message.Currency,
            Ordering.Domain.Enums.PaymentStatus.Pending,
            ProviderReference: null);

        var orderId = message.OrderId == Guid.Empty
            ? Guid.NewGuid()
            : message.OrderId;

        var order = new OrderDto(
            Id: orderId,
            CustomerId: message.CustomerId,
            OrderName: message.UserName,
            ShippingAddress: shippingAddress,
            BillingAddress: shippingAddress,
            Payment: payment,
            Status: Ordering.Domain.Enums.OrderStatus.AwaitingPayment,
            OrderItems: message.Items
                .Select(item => new OrderItemDto(
                    orderId,
                    item.ProductId,
                    item.Quantity,
                    item.Price))
                .ToList());

        return new CreateOrderCommand(order);
    }
}
