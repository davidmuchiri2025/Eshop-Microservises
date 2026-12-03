using Microsoft.Extensions.Options;

namespace Auth.API.Services;

public interface IAuthCookieService
{
    void SetRefreshToken(HttpContext context, string refreshToken);
    void ClearRefreshToken(HttpContext context);
    string? GetRefreshToken(HttpContext context);
}

public sealed class AuthCookieService(
    IOptions<JwtOptions> jwtOptions,
    IWebHostEnvironment environment) : IAuthCookieService
{
    private readonly JwtOptions _jwt = jwtOptions.Value;

    // Behind the gateway TLS terminates before Auth.API, so treat non-development
    // cookies as secure even when the proxied request arrives over HTTP.
    private bool UseSecureCookie(HttpContext context) =>
        context.Request.IsHttps || !environment.IsDevelopment();

    public void SetRefreshToken(HttpContext context, string refreshToken)
    {
        context.Response.Cookies.Append(_jwt.RefreshCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = UseSecureCookie(context),
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddDays(_jwt.RefreshTokenDays)
        });
    }

    public void ClearRefreshToken(HttpContext context)
    {
        context.Response.Cookies.Delete(_jwt.RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = UseSecureCookie(context),
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });
    }

    public string? GetRefreshToken(HttpContext context) =>
        context.Request.Cookies.TryGetValue(_jwt.RefreshCookieName, out var token)
            ? token
            : null;
}
