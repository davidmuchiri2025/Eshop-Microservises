using Ordering.Domain.Enums;

namespace Ordering.Application.Dtos;

public record PaymentDto(
    int PaymentMethod,
    decimal Amount,
    string Currency,
    PaymentStatus Status,
    string? ProviderReference);
