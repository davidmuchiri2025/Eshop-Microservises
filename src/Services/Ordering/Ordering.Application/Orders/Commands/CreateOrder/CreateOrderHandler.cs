using System.Net;

namespace Ordering.Application.Orders.Commands.CreateOrder;
public class CreateOrderHandler(IApplicationDbContext dbContext)
    : ICommandHandler<CreateOrderCommand, CreateOrderResult>
{
    public async Task<CreateOrderResult> Handle(CreateOrderCommand command, CancellationToken cancellationToken)
    {
        //create Order entity from command object
        //save to database
        //return result 

        var orderId = command.Order.Id == Guid.Empty
            ? Guid.NewGuid()
            : command.Order.Id;

        // Basket checkout events can be delivered more than once; keep order creation idempotent.
        if (await dbContext.Orders.AnyAsync(
                order => order.Id == OrderId.Of(orderId),
                cancellationToken))
        {
            return new CreateOrderResult(orderId);
        }

        var order = CreateNewOrder(command.Order, orderId);

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateOrderResult(order.Id.Value);
    }

    private Order CreateNewOrder(OrderDto orderDto, Guid orderId)
    {
        var shippingAddress = Address.Of(
            orderDto.ShippingAddress.FirstName,
            orderDto.ShippingAddress.LastName,
            orderDto.ShippingAddress.EmailAddress,
            orderDto.ShippingAddress.PhoneNumber,
            orderDto.ShippingAddress.AddressLine,
            orderDto.ShippingAddress.City,
            orderDto.ShippingAddress.County,
            orderDto.ShippingAddress.Country,
            orderDto.ShippingAddress.PostalCode);

        var billingAddress = Address.Of(
            orderDto.BillingAddress.FirstName,
            orderDto.BillingAddress.LastName,
            orderDto.BillingAddress.EmailAddress,
            orderDto.BillingAddress.PhoneNumber,
            orderDto.BillingAddress.AddressLine,
            orderDto.BillingAddress.City,
            orderDto.BillingAddress.County,
            orderDto.BillingAddress.Country,
            orderDto.BillingAddress.PostalCode);

        var newOrder = Order.Create(
                id: OrderId.Of(orderId),
                customerId: CustomerId.Of(orderDto.CustomerId),
                orderName: OrderName.Of(orderDto.OrderName),
                shippingAddress: shippingAddress,
                billingAddress: billingAddress,
                payment: Payment.Of(
                    orderDto.Payment.PaymentMethod,
                    orderDto.Payment.Amount,
                    orderDto.Payment.Currency,
                    orderDto.Payment.Status,
                    orderDto.Payment.ProviderReference)
                );

        foreach (var orderItemDto in orderDto.OrderItems)
        {
            newOrder.Add(ProductId.Of(orderItemDto.ProductId), orderItemDto.Quantity, orderItemDto.Price);
        }
        return newOrder;
    }
}
