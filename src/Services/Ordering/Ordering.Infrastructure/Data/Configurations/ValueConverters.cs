using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Ordering.Domain.ValueObjects;

namespace Ordering.Infrastructure.Data.Configurations;

public sealed class OrderIdConverter : ValueConverter<OrderId, Guid>
{
    public OrderIdConverter() : base(id => id.Value, value => OrderId.Of(value)) { }
}

public sealed class CustomerIdConverter : ValueConverter<CustomerId, Guid>
{
    public CustomerIdConverter() : base(id => id.Value, value => CustomerId.Of(value)) { }
}

public sealed class ProductIdConverter : ValueConverter<ProductId, Guid>
{
    public ProductIdConverter() : base(id => id.Value, value => ProductId.Of(value)) { }
}

public sealed class OrderNameConverter : ValueConverter<OrderName, string>
{
    public OrderNameConverter() : base(name => name.Value, value => OrderName.Of(value)) { }
}
