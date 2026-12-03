using System.Security.Cryptography;
using System.Text;
using Auth.API.Data;
using Microsoft.Extensions.Options;

namespace Auth.API.Services;

public interface IRefreshTokenService
{
    Task<string> IssueAsync(ApplicationUser user, string? ipAddress, CancellationToken cancellationToken = default);
    Task<RefreshTokenRotationResult?> RotateAsync(string rawToken, string? ipAddress, CancellationToken cancellationToken = default);
    Task RevokeAsync(string rawToken, string? ipAddress, CancellationToken cancellationToken = default);
}

public sealed record RefreshTokenRotationResult(ApplicationUser User, string RefreshToken);

public sealed class RefreshTokenService(
    AuthDbContext dbContext,
    IOptions<JwtOptions> jwtOptions) : IRefreshTokenService
{
    private readonly JwtOptions _jwt = jwtOptions.Value;

    public async Task<string> IssueAsync(
        ApplicationUser user,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var rawToken = CreateRawToken();
        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = Hash(rawToken),
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays),
            CreatedByIp = ipAddress
        };

        dbContext.RefreshTokens.Add(refreshToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        return rawToken;
    }

    public async Task<RefreshTokenRotationResult?> RotateAsync(
        string rawToken,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = Hash(rawToken);
        var existing = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (existing is null || !existing.IsActive)
            return null;

        var user = await dbContext.Users
            .SingleOrDefaultAsync(candidate => candidate.Id == existing.UserId, cancellationToken);

        if (user is null)
            return null;

        var replacementRawToken = CreateRawToken();
        var replacementHash = Hash(replacementRawToken);

        existing.RevokedAtUtc = DateTime.UtcNow;
        existing.RevokedByIp = ipAddress;
        existing.ReplacedByTokenHash = replacementHash;

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = replacementHash,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays),
            CreatedByIp = ipAddress
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new RefreshTokenRotationResult(user, replacementRawToken);
    }

    public async Task RevokeAsync(
        string rawToken,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = Hash(rawToken);
        var existing = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (existing is null || existing.RevokedAtUtc is not null)
            return;

        existing.RevokedAtUtc = DateTime.UtcNow;
        existing.RevokedByIp = ipAddress;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string CreateRawToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');

    private static string Hash(string rawToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
