using System.Security.Claims;
using BuildingBlocks.Authentication;
using BuildingBlocks.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Payment.API.Data;
using Payment.API.Models;
using Payment.API.Options;
using Payment.API.Services;

namespace Payment.API.Endpoints;

public sealed record InitiateMpesaPaymentRequest(Guid OrderId, string? PhoneNumber);

public sealed record InitiateMpesaPaymentResponse(
    Guid PaymentId,
    string Status,
    string CustomerMessage,
    string? ProviderReference);

public sealed class InitiateMpesaPayment : ICarterModule
{
    private const int OrderStatusAwaitingPayment = 0;
    private const int OrderStatusPaymentFailed = 7;
    private const int PaymentStatusPaid = 1;

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/payments/mpesa/stkpush", async Task<IResult> (
            HttpContext httpContext,
            ClaimsPrincipal user,
            InitiateMpesaPaymentRequest request,
            PaymentDbContext dbContext,
            IOrderingClient orderingClient,
            IDarajaClient darajaClient,
            IOptions<MpesaOptions> mpesaOptions,
            ILogger<InitiateMpesaPayment> logger,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetCustomerId(out var customerId))
                return Results.Unauthorized();

            var mpesa = mpesaOptions.Value;
            if (!mpesa.IsConfigured)
            {
                return Results.Problem(
                    "M-Pesa is not configured on the server.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            var accessToken = PaymentEndpointHelpers.GetBearerToken(httpContext);
            if (accessToken is null)
                return Results.Unauthorized();

            OrderSnapshot order;
            try
            {
                order = await orderingClient.GetOrderAsync(
                    request.OrderId,
                    accessToken,
                    cancellationToken);
            }
            catch (NotFoundException)
            {
                return Results.NotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                logger.LogError(exception, "Could not load order {OrderId} from Ordering", request.OrderId);
                return Results.Problem(
                    "Could not reach the order service. Please try again.",
                    statusCode: StatusCodes.Status502BadGateway);
            }

            if (order.CustomerId != customerId)
                return Results.Forbid();

            if (order.PaymentMethod != (int)PaymentProvider.Mpesa)
            {
                return Results.BadRequest(new
                {
                    Message = "This order is not configured for M-Pesa payment."
                });
            }

            if (order.PaymentStatus == PaymentStatusPaid
                || order.OrderStatus is not (OrderStatusAwaitingPayment or OrderStatusPaymentFailed))
            {
                return Results.BadRequest(new
                {
                    Message = "This order is not awaiting payment."
                });
            }

            if (order.Amount <= 0)
            {
                return Results.BadRequest(new
                {
                    Message = "The order amount must be greater than zero."
                });
            }

            if (order.Amount != decimal.Truncate(order.Amount))
            {
                return Results.BadRequest(new
                {
                    Message = "M-Pesa payments must be a whole KES amount."
                });
            }

            var rawPhone = request.PhoneNumber ?? order.PhoneNumber;
            if (string.IsNullOrWhiteSpace(rawPhone))
            {
                return Results.BadRequest(new
                {
                    Message = "A phone number is required for M-Pesa payment."
                });
            }

            string phone;
            try
            {
                phone = KenyanPhone.Normalize(rawPhone);
            }
            catch (BadRequestException exception)
            {
                return Results.BadRequest(new { Message = exception.Message });
            }

            var activePayment = await dbContext.Payments
                .Where(payment => payment.OrderId == request.OrderId
                    && payment.Provider == PaymentProvider.Mpesa
                    && (payment.Status == PaymentTransactionStatus.Pending
                        || payment.Status == PaymentTransactionStatus.Processing)
                    && payment.CreatedAtUtc > DateTime.UtcNow.AddMinutes(-2))
                .OrderByDescending(payment => payment.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (activePayment is not null)
            {
                return Results.Conflict(new
                {
                    Message = "An M-Pesa payment is already in progress for this order. " +
                              "Check your phone or wait a couple of minutes before trying again."
                });
            }

            var now = DateTime.UtcNow;
            var payment = new PaymentTransaction
            {
                Id = Guid.NewGuid(),
                OrderId = request.OrderId,
                CustomerId = customerId,
                Provider = PaymentProvider.Mpesa,
                Amount = order.Amount,
                Currency = string.IsNullOrWhiteSpace(order.Currency) ? "KES" : order.Currency,
                Status = PaymentTransactionStatus.Pending,
                PhoneNumber = phone,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            dbContext.Payments.Add(payment);
            await dbContext.SaveChangesAsync(cancellationToken);

            var accountReference = BuildAccountReference(mpesa.AccountReferencePrefix, request.OrderId);

            DarajaStkPushResult result;
            try
            {
                result = await darajaClient.StkPushAsync(
                    phone,
                    order.Amount,
                    accountReference,
                    "eShop order",
                    cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "M-Pesa STK push request failed for order {OrderId}",
                    request.OrderId);

                payment.Status = PaymentTransactionStatus.Failed;
                payment.FailureReason = "Could not reach M-Pesa. Please try again.";
                payment.CompletedAtUtc = DateTime.UtcNow;
                payment.UpdatedAtUtc = payment.CompletedAtUtc.Value;
                await dbContext.SaveChangesAsync(cancellationToken);

                return Results.Problem(
                    "Could not start the M-Pesa payment. Please try again.",
                    statusCode: StatusCodes.Status502BadGateway);
            }

            payment.MerchantRequestId = result.MerchantRequestId;
            payment.ProviderReference = result.CheckoutRequestId;
            payment.UpdatedAtUtc = DateTime.UtcNow;

            if (!result.Success || string.IsNullOrWhiteSpace(result.CheckoutRequestId))
            {
                payment.Status = PaymentTransactionStatus.Failed;
                payment.FailureReason = result.ErrorMessage
                    ?? result.ResponseDescription
                    ?? "M-Pesa rejected the payment request.";
                payment.CompletedAtUtc = DateTime.UtcNow;
                payment.UpdatedAtUtc = payment.CompletedAtUtc.Value;
                await dbContext.SaveChangesAsync(cancellationToken);

                return Results.BadRequest(new { Message = payment.FailureReason });
            }

            payment.Status = PaymentTransactionStatus.Processing;
            await dbContext.SaveChangesAsync(cancellationToken);

            return Results.Ok(new InitiateMpesaPaymentResponse(
                payment.Id,
                payment.Status.ToString(),
                result.CustomerMessage
                    ?? "Check your phone and enter your M-Pesa PIN to complete the payment.",
                payment.ProviderReference));
        })
        .RequireAuthorization(AuthPolicies.CustomerOnly)
        .WithName("InitiateMpesaPayment")
        .Produces<InitiateMpesaPaymentResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status502BadGateway)
        .WithSummary("Initiate an M-Pesa STK Push")
        .WithDescription(
            "Validates the order with Ordering using the customer's forwarded JWT, " +
            "then asks Safaricom to prompt the customer's phone for payment.");
    }

    private static string BuildAccountReference(string prefix, Guid orderId)
    {
        var cleanPrefix = string.IsNullOrWhiteSpace(prefix)
            ? "ESHOP"
            : new string(prefix.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

        var reference = $"{cleanPrefix}{orderId.ToString("N")[^6..]}";
        return reference.Length <= 12 ? reference : reference[..12];
    }
}
