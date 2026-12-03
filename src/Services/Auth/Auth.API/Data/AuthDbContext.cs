using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Auth.API.Data;

public sealed class AuthDbContext(DbContextOptions<AuthDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>().ToTable("Users");
        builder.Entity<ApplicationRole>().ToTable("Roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");

        builder.Entity<RefreshToken>(token =>
        {
            token.ToTable("RefreshTokens");
            token.HasKey(x => x.Id);
            token.HasIndex(x => x.TokenHash).IsUnique();
            token.HasIndex(x => x.UserId);
            token.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            token.Property(x => x.ReplacedByTokenHash).HasMaxLength(64);
            token.Property(x => x.CreatedByIp).HasMaxLength(64);
            token.Property(x => x.RevokedByIp).HasMaxLength(64);
        });
    }
}
