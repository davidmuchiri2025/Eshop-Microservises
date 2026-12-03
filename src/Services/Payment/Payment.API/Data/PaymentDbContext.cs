using Microsoft.EntityFrameworkCore;
using Payment.API.Models;

namespace Payment.API.Data;

public sealed class PaymentDbContext(DbContextOptions<PaymentDbContext> options)
    : DbContext(options)
{
    public DbSet<PaymentTransaction> Payments => Set<PaymentTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PaymentTransaction>(payment =>
        {
            payment.ToTable("Payments");
            payment.HasKey(x => x.Id);

            payment.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            payment.Property(x => x.Amount).HasPrecision(18, 2);
            payment.Property(x => x.PhoneNumber).HasMaxLength(20);
            payment.Property(x => x.MerchantRequestId).HasMaxLength(100);
            payment.Property(x => x.ProviderReference).HasMaxLength(100);
            payment.Property(x => x.ReceiptNumber).HasMaxLength(50);
            payment.Property(x => x.FailureReason).HasMaxLength(500);
            payment.Property(x => x.CallbackPayload).HasColumnType("text");

            payment.HasIndex(x => x.OrderId);
            payment.HasIndex(x => x.CustomerId);
            payment.HasIndex(x => new { x.Provider, x.ProviderReference });
        });
    }
}
