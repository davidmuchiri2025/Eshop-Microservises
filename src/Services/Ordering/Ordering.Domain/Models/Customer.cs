using Ordering.Domain.ValueObjects;

namespace Ordering.Domain.Models;

public class Customer
{
    public CustomerId Id { get; private set; } = default!;
    public string Name { get; private set; } = default!;

    private Customer()
    {
    }

    private Customer(CustomerId id, string name)
    {
        Id = id;
        Name = name;
    }

    public static Customer Create(CustomerId id, string name) => new(id, name);
}
