using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ordering.Domain.Models;

namespace Ordering.Infrastructure.Data.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id)
               .HasConversion(new OrderIdConverter())
               .ValueGeneratedNever();

        builder.Property(order => order.CustomerId)
               .HasConversion(new CustomerIdConverter());

        builder.Property(order => order.OrderName)
               .HasConversion(new OrderNameConverter())
               .HasMaxLength(200);

        builder.OwnsOne(order => order.ShippingAddress, address =>
        {
            address.WithOwner();
            address.Property(x => x.EmailAddress).HasMaxLength(256);
        });

        builder.OwnsOne(order => order.BillingAddress, address =>
        {
            address.WithOwner();
            address.Property(x => x.EmailAddress).HasMaxLength(256);
        });

        builder.OwnsOne(order => order.Payment);

        builder.Ignore(order => order.DomainEvents);

        builder.Navigation(order => order.OrderItems)
               .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
