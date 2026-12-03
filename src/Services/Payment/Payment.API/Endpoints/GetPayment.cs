using System.Security.Claims;
using BuildingBlocks.Authentication;
using Microsoft.EntityFrameworkCore;
using Payment.API.Data;
using Payment.API.Services;

namespace Payment.API.Endpoints;

public sealed class GetPayment : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/payments/{id:guid}", async Task<IResult> (
            Guid id,
            ClaimsPrincipal user,
            PaymentDbContext dbContext,
            IDarajaClient darajaClient,
            IPaymentCompletionService completionService,
            ILogger<GetPayment> logger,
            CancellationToken cancellationToken) =>
        {
            var payment = await dbContext.Payments
                .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

            if (payment is null)
                return Results.NotFound();

            if (!IsAllowed(user, payment.CustomerId))
                return Results.Forbid();

            await PaymentEndpointHelpers.RefreshFromMpesaAsync(
                payment,
                darajaClient,
                completionService,
                logger,
                cancellationToken);

            return Results.Ok(PaymentResponse.From(payment));
        })
        .RequireAuthorization(AuthPolicies.AuthenticatedUser)
        .WithName("GetPayment")
        .Produces<PaymentResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithSummary("Get a payment")
        .WithDescription("Returns a payment. Customers may only read their own payments.");
    }

    internal static bool IsAllowed(ClaimsPrincipal user, Guid customerId) =>
        user.IsInRole(AuthRoles.Admin)
        || (user.TryGetCustomerId(out var currentCustomerId) && currentCustomerId == customerId);
}
