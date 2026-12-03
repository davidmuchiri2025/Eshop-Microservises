using System.Security.Claims;
using BuildingBlocks.Authentication;

namespace Basket.API.Basket.CheckoutBasket;

public record CheckoutBasketRequest(BasketCheckoutDto BasketCheckoutDto);
public record CheckoutBasketResponse(bool IsSuccess, Guid? OrderId);

public class CheckoutBasketEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/basket/checkout", async Task<IResult> (
            ClaimsPrincipal user,
            CheckoutBasketRequest request,
            ISender sender) =>
        {
            if (!user.TryGetUserId(out var userId) || !user.TryGetCustomerId(out var customerId))
                return Results.Unauthorized();

            if (request.BasketCheckoutDto is null)
                return Results.BadRequest(new { Message = "Checkout details are required." });

            // Identity comes from the JWT, not from the request body.
            request.BasketCheckoutDto.UserName = userId.ToString();
            request.BasketCheckoutDto.CustomerId = customerId;

            var command = request.Adapt<CheckoutBasketCommand>();
            var result = await sender.Send(command);

            return Results.Ok(result.Adapt<CheckoutBasketResponse>());
        })
        .RequireAuthorization(AuthPolicies.CustomerOnly)
        .WithName("CheckoutBasket")
        .Produces<CheckoutBasketResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .WithSummary("Checkout Basket")
        .WithDescription("Publishes the checkout event using the authenticated customer's identity.");
    }
}
