using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ordering.Domain.Models;

namespace Ordering.Infrastructure.Data.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id)
               .HasConversion(new ProductIdConverter())
               .ValueGeneratedNever();

        builder.Property(product => product.Name).HasMaxLength(200);
        builder.Property(product => product.Price).HasColumnType("decimal(18,2)");
    }
}
