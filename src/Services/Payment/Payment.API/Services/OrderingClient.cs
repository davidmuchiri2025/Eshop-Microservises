using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BuildingBlocks.Exceptions;

namespace Payment.API.Services;

public sealed record OrderSnapshot(
    Guid Id,
    Guid CustomerId,
    decimal Amount,
    string Currency,
    int PaymentMethod,
    int OrderStatus,
    int PaymentStatus,
    string? PhoneNumber);

public interface IOrderingClient
{
    Task<OrderSnapshot> GetOrderAsync(
        Guid orderId,
        string accessToken,
        CancellationToken cancellationToken);
}

public sealed class OrderingClient(HttpClient httpClient) : IOrderingClient
{
    public async Task<OrderSnapshot> GetOrderAsync(
        Guid orderId,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"orders/id/{orderId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new NotFoundException("Order", orderId);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            throw new UnauthorizedAccessException("You are not allowed to pay for this order.");

        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<GetOrderByIdResponse>(cancellationToken);
        var order = payload?.Order;

        if (order is null)
            throw new NotFoundException("Order", orderId);

        return new OrderSnapshot(
            order.Id,
            order.CustomerId,
            order.Payment.Amount,
            string.IsNullOrWhiteSpace(order.Payment.Currency) ? "KES" : order.Payment.Currency,
            order.Payment.PaymentMethod,
            order.Status,
            order.Payment.Status,
            order.ShippingAddress.PhoneNumber);
    }

    private sealed record GetOrderByIdResponse(OrderPayload Order);

    private sealed record OrderPayload(
        Guid Id,
        Guid CustomerId,
        AddressPayload ShippingAddress,
        PaymentPayload Payment,
        int Status);

    private sealed record AddressPayload(string? PhoneNumber);

    private sealed record PaymentPayload(
        decimal Amount,
        string Currency,
        int PaymentMethod,
        int Status);
}
