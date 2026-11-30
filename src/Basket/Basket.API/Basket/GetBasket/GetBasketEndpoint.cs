using System.Security.Claims;
using BuildingBlocks.Authentication;

namespace Basket.API.Basket.GetBasket;

public record GetBasketResponse(ShoppingCart Cart);

public class GetBasketEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/basket", async Task<IResult> (ClaimsPrincipal user, ISender sender) =>
        {
            if (!user.TryGetUserId(out var userId))
                return Results.Unauthorized();

            var result = await sender.Send(new GetBasketQuery(userId.ToString()));

            return Results.Ok(result.Adapt<GetBasketResponse>());
        })
        .RequireAuthorization(AuthPolicies.CustomerOnly)
        .WithName("GetBasket")
        .Produces<GetBasketResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .WithSummary("Get current customer's basket")
        .WithDescription("Returns the basket owned by the authenticated customer.");
    }
}
