using Ordering.Domain.Models;
using Ordering.Domain.ValueObjects;

namespace Ordering.Application.Extensions;

public static class OrderExtensions
{
    public static IEnumerable<OrderDto> ToOrderDtoList(this IEnumerable<Order> orders) =>
        orders.Select(ToOrderDto);

    public static OrderDto ToOrderDto(this Order order)
    {
        return new OrderDto(
            Id: order.Id.Value,
            CustomerId: order.CustomerId.Value,
            OrderName: order.OrderName.Value,
            ShippingAddress: ToAddressDto(order.ShippingAddress),
            BillingAddress: ToAddressDto(order.BillingAddress),
            Payment: new PaymentDto(
                order.Payment.PaymentMethod,
                order.Payment.Amount,
                order.Payment.Currency,
                order.Payment.Status,
                order.Payment.ProviderReference),
            Status: order.Status,
            OrderItems: order.OrderItems
                .Select(item => new OrderItemDto(
                    item.OrderId.Value,
                    item.ProductId.Value,
                    item.Quantity,
                    item.Price))
                .ToList());
    }

    private static AddressDto ToAddressDto(Address address) =>
        new(
            address.FirstName,
            address.LastName,
            address.EmailAddress,
            address.PhoneNumber,
            address.AddressLine,
            address.City,
            address.County,
            address.Country,
            address.PostalCode);
}
