namespace BuildingBlocks.Messaging.Events;

public record PaymentSucceededIntegrationEvent : IntegrationEvent
{
    public Guid PaymentId { get; set; }
    public Guid OrderId { get; set; }
    public string Provider { get; set; } = default!;
    public string ProviderReference { get; set; } = default!;
    public string? ReceiptNumber { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "KES";
}

public record PaymentFailedIntegrationEvent : IntegrationEvent
{
    public Guid PaymentId { get; set; }
    public Guid OrderId { get; set; }
    public string Provider { get; set; } = default!;
    public string? ProviderReference { get; set; }
    public string? FailureReason { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "KES";
}
