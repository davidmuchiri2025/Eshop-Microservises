using BuildingBlocks.Messaging.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace Ordering.Application.Orders.EventHandlers.Integration;

public sealed class PaymentSucceededEventHandler(
    IApplicationDbContext dbContext,
    ILogger<PaymentSucceededEventHandler> logger)
    : IConsumer<PaymentSucceededIntegrationEvent>
{
    public async Task Consume(ConsumeContext<PaymentSucceededIntegrationEvent> context)
    {
        var message = context.Message;
        var order = await dbContext.Orders.FindAsync([OrderId.Of(message.OrderId)], context.CancellationToken);

        if (order is null)
        {
            logger.LogWarning("Payment succeeded for unknown order {OrderId}", message.OrderId);
            return;
        }

        if (order.Status is Ordering.Domain.Enums.OrderStatus.Paid or Ordering.Domain.Enums.OrderStatus.Processing)
            return;

        order.MarkPaid(message.ProviderReference);
        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class PaymentFailedEventHandler(
    IApplicationDbContext dbContext,
    ILogger<PaymentFailedEventHandler> logger)
    : IConsumer<PaymentFailedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<PaymentFailedIntegrationEvent> context)
    {
        var message = context.Message;
        var order = await dbContext.Orders.FindAsync([OrderId.Of(message.OrderId)], context.CancellationToken);

        if (order is null)
        {
            logger.LogWarning("Payment failed for unknown order {OrderId}", message.OrderId);
            return;
        }

        if (order.Status is Ordering.Domain.Enums.OrderStatus.Paid
            or Ordering.Domain.Enums.OrderStatus.Processing
            or Ordering.Domain.Enums.OrderStatus.Packed
            or Ordering.Domain.Enums.OrderStatus.Shipped
            or Ordering.Domain.Enums.OrderStatus.Delivered)
        {
            return;
        }

        order.MarkPaymentFailed(message.FailureReason);
        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}
