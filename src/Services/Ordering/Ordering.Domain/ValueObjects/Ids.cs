namespace Ordering.Domain.ValueObjects;

public record OrderId(Guid Value)
{
    public static OrderId Of(Guid value) => new(value);

    public static implicit operator Guid(OrderId id) => id.Value;
}

public record CustomerId(Guid Value)
{
    public static CustomerId Of(Guid value) => new(value);

    public static implicit operator Guid(CustomerId id) => id.Value;
}

public record ProductId(Guid Value)
{
    public static ProductId Of(Guid value) => new(value);

    public static implicit operator Guid(ProductId id) => id.Value;
}

public record OrderName(string Value)
{
    public static OrderName Of(string value) => new(value);
}
