namespace Auth.API.Endpoints.Refresh;

public record RefreshResponse(AuthTokenResult Token);

public class RefreshEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/refresh", async (
            HttpContext context,
            IRefreshTokenService refreshTokenService,
            ITokenService tokenService,
            IAuthCookieService cookies,
            UserManager<ApplicationUser> userManager) =>
        {
            var rawToken = cookies.GetRefreshToken(context);
            if (string.IsNullOrWhiteSpace(rawToken))
                return Results.Unauthorized();

            var rotation = await refreshTokenService.RotateAsync(
                rawToken,
                context.Connection.RemoteIpAddress?.ToString(),
                context.RequestAborted);

            if (rotation is null)
            {
                cookies.ClearRefreshToken(context);
                return Results.Unauthorized();
            }

            var roles = (await userManager.GetRolesAsync(rotation.User)).ToArray();
            var accessToken = tokenService.CreateAccessToken(rotation.User, roles);

            cookies.SetRefreshToken(context, rotation.RefreshToken);

            return Results.Ok(new RefreshResponse(accessToken));
        })
        .AllowAnonymous()
        .WithName("Refresh")
        .Produces<RefreshResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .WithSummary("Refresh access token")
        .WithDescription("Rotates the HttpOnly refresh token and returns a new short-lived access token.");
    }
}
