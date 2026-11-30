using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Auth.API.Services;

public sealed class TokenService(JwtOptions jwt) : ITokenService
{
    public AuthTokenResult CreateAccessToken(ApplicationUser user, IReadOnlyCollection<string> roles)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(jwt.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(AuthClaims.UserId, user.Id.ToString()),
            new(AuthClaims.CustomerId, user.CustomerId.ToString()),
            new(AuthClaims.Email, user.Email ?? string.Empty),
            new(AuthClaims.UserName, user.UserName ?? user.Email ?? user.Id.ToString())
        };

        claims.AddRange(roles.Select(role => new Claim(AuthClaims.Role, role)));

        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            NotBefore = DateTime.UtcNow.AddMinutes(-1),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
                SecurityAlgorithms.HmacSha256)
        });

        return new AuthTokenResult(
            handler.WriteToken(token),
            "Bearer",
            expiresAt,
            roles.ToArray());
    }
}
