using System.Security.Claims;
using BuildingBlocks.Authentication;

namespace Basket.API.Basket.StoreBasket;

public record StoreBasketRequest(ShoppingCart Cart);
public record StoreBasketResponse(string UserName);

public class StoreBasketEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/basket", async Task<IResult> (
            ClaimsPrincipal user,
            StoreBasketRequest request,
            ISender sender) =>
        {
            if (!user.TryGetUserId(out var userId))
                return Results.Unauthorized();

            if (request.Cart is null)
                return Results.BadRequest(new { Message = "Cart is required." });

            // Never trust a client-supplied identity.
            request.Cart.UserName = userId.ToString();

            var command = request.Adapt<StoreBasketCommand>();
            var result = await sender.Send(command);

            return Results.Created($"/basket", result.Adapt<StoreBasketResponse>());
        })
        .RequireAuthorization(AuthPolicies.CustomerOnly)
        .WithName("StoreBasket")
        .Produces<StoreBasketResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .WithSummary("Store current customer's basket")
        .WithDescription("Stores the basket for the authenticated customer.");
    }
}
