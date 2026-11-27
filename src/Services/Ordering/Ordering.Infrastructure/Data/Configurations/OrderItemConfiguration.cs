using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ordering.Domain.Models;

namespace Ordering.Infrastructure.Data.Configurations;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.HasKey(item => new { item.OrderId, item.ProductId });

        builder.Property(item => item.OrderId)
               .HasConversion(new OrderIdConverter());

        builder.Property(item => item.ProductId)
               .HasConversion(new ProductIdConverter());

        builder.Property(item => item.Price).HasColumnType("decimal(18,2)");
    }
}
