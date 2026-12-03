namespace Auth.API.Endpoints.Logout;

public class LogoutEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/logout", async (
            HttpContext context,
            IRefreshTokenService refreshTokenService,
            IAuthCookieService cookies) =>
        {
            var rawToken = cookies.GetRefreshToken(context);
            if (!string.IsNullOrWhiteSpace(rawToken))
            {
                await refreshTokenService.RevokeAsync(
                    rawToken,
                    context.Connection.RemoteIpAddress?.ToString(),
                    context.RequestAborted);
            }

            cookies.ClearRefreshToken(context);
            return Results.NoContent();
        })
        .AllowAnonymous()
        .WithName("Logout")
        .Produces(StatusCodes.Status204NoContent)
        .WithSummary("Sign out")
        .WithDescription("Revokes the current refresh token and clears the cookie.");
    }
}
