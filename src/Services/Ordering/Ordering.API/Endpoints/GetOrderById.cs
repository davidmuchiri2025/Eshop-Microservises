using BuildingBlocks.Authentication;
using Ordering.Application.Orders.Queries.GetOrderById;
using System.Security.Claims;

namespace Ordering.API.Endpoints;

public record GetOrderByIdResponse(OrderDto Order);

public class GetOrderById : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/orders/id/{id:guid}", async Task<IResult> (
            Guid id,
            ClaimsPrincipal user,
            ISender sender) =>
        {
            var result = await sender.Send(new GetOrderByIdQuery(id));

            // Admins can read any order. Customers can only read their own.
            if (!user.IsInRole(AuthRoles.Admin))
            {
                if (!user.TryGetCustomerId(out var customerId) ||
                    result.Order.CustomerId != customerId)
                {
                    return Results.Forbid();
                }
            }

            return Results.Ok(result.Adapt<GetOrderByIdResponse>());
        })
        .RequireAuthorization(AuthPolicies.AuthenticatedUser)
        .WithName("GetOrderById")
        .Produces<GetOrderByIdResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithSummary("Get Order By Id")
        .WithDescription("Returns a single order by id. Customers may only read their own orders.");
    }
}
