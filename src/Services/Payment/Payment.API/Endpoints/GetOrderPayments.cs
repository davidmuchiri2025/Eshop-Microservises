using System.Security.Claims;
using BuildingBlocks.Authentication;
using Microsoft.EntityFrameworkCore;
using Payment.API.Data;
using Payment.API.Services;

namespace Payment.API.Endpoints;

public sealed record GetOrderPaymentsResponse(IEnumerable<PaymentResponse> Payments);

public sealed class GetOrderPayments : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/payments/order/{orderId:guid}", async Task<IResult> (
            Guid orderId,
            ClaimsPrincipal user,
            PaymentDbContext dbContext,
            IDarajaClient darajaClient,
            IPaymentCompletionService completionService,
            ILogger<GetOrderPayments> logger,
            CancellationToken cancellationToken) =>
        {
            var payments = await dbContext.Payments
                .Where(candidate => candidate.OrderId == orderId)
                .OrderByDescending(candidate => candidate.CreatedAtUtc)
                .ToListAsync(cancellationToken);

            if (!user.IsInRole(AuthRoles.Admin))
            {
                if (!user.TryGetCustomerId(out var customerId))
                    return Results.Unauthorized();

                if (payments.Count > 0 && payments.Any(payment => payment.CustomerId != customerId))
                    return Results.Forbid();
            }

            foreach (var payment in payments)
            {
                await PaymentEndpointHelpers.RefreshFromMpesaAsync(
                    payment,
                    darajaClient,
                    completionService,
                    logger,
                    cancellationToken);
            }

            return Results.Ok(new GetOrderPaymentsResponse(payments.Select(PaymentResponse.From)));
        })
        .RequireAuthorization(AuthPolicies.AuthenticatedUser)
        .WithName("GetOrderPayments")
        .Produces<GetOrderPaymentsResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .WithSummary("Get payments for an order")
        .WithDescription("Returns the payment attempts for an order. Customers may only read their own orders.");
    }
}
