using MediatR;
using Ordering.Domain.Models;

namespace Ordering.Domain.Events;

public record OrderCreatedEvent(Order order) : INotification;

public record OrderUpdatedEvent(Order order) : INotification;
