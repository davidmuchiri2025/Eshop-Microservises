using System.Security.Claims;
using BuildingBlocks.Authentication;

namespace Basket.API.Basket.DeleteBasket;

public record DeleteBasketResponse(bool IsSuccess);

public class DeleteBasketEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapDelete("/basket", async Task<IResult> (ClaimsPrincipal user, ISender sender) =>
        {
            if (!user.TryGetUserId(out var userId))
                return Results.Unauthorized();

            var result = await sender.Send(new DeleteBasketCommand(userId.ToString()));

            return Results.Ok(result.Adapt<DeleteBasketResponse>());
        })
        .RequireAuthorization(AuthPolicies.CustomerOnly)
        .WithName("DeleteBasket")
        .Produces<DeleteBasketResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .WithSummary("Delete current customer's basket")
        .WithDescription("Deletes the basket owned by the authenticated customer.");
    }
}
