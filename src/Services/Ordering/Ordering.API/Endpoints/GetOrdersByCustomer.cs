using BuildingBlocks.Authentication;
using Ordering.Application.Orders.Queries.GetOrdersByCustomer;
using System.Security.Claims;

namespace Ordering.API.Endpoints;

public record GetOrdersByCustomerResponse(IEnumerable<OrderDto> Orders);

public class GetOrdersByCustomer : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/orders/customer/me", async Task<IResult> (ClaimsPrincipal user, ISender sender) =>
        {
            if (!user.TryGetCustomerId(out var customerId))
                return Results.Unauthorized();

            var result = await sender.Send(new GetOrdersByCustomerQuery(customerId));

            return Results.Ok(result.Adapt<GetOrdersByCustomerResponse>());
        })
        .RequireAuthorization(AuthPolicies.CustomerOnly)
        .WithName("GetMyOrders")
        .Produces<GetOrdersByCustomerResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithSummary("Get My Orders")
        .WithDescription("Returns orders for the authenticated customer.");
    }
}
