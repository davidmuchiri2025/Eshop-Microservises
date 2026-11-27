using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Models;
using Ordering.Domain.ValueObjects;

namespace Ordering.Infrastructure.Data.Extensions;

public static class DatabaseExtensions
{
    public static async Task InitialiseDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // The sample uses a development database with no migration history.
        await context.Database.EnsureCreatedAsync();
        await SeedAsync(context);
    }

    private static async Task SeedAsync(ApplicationDbContext context)
    {
        if (!await context.Customers.AnyAsync())
        {
            context.Customers.Add(Customer.Create(
                CustomerId.Of(new Guid("6b3dc11b-4e5d-4b9e-97b1-6b0f9c0e0f2e")),
                "SwN"));
        }

        if (!await context.Products.AnyAsync())
        {
            context.Products.AddRange(
                Product.Create(
                    ProductId.Of(new Guid("5334c996-8457-4cf0-815c-ed2b77c4ff61")),
                    "IPhone X",
                    900m),
                Product.Create(
                    ProductId.Of(new Guid("c67d6323-e8b1-4bdf-9a75-b0d0d2e7e914")),
                    "Samsung 10",
                    800m));
        }

        await context.SaveChangesAsync();
    }
}
