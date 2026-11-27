using Ordering.Domain.ValueObjects;

namespace Ordering.Domain.Models;

public class Product
{
    public ProductId Id { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public decimal Price { get; private set; }

    private Product()
    {
    }

    private Product(ProductId id, string name, decimal price)
    {
        Id = id;
        Name = name;
        Price = price;
    }

    public static Product Create(ProductId id, string name, decimal price) => new(id, name, price);
}
