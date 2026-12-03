namespace Auth.API.Endpoints.Login;

public record LoginRequest(string Email, string Password);
public record LoginResponse(AuthTokenResult Token, string DisplayName, IReadOnlyCollection<string> Roles);

public class LoginEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/login", async (
            HttpContext context,
            LoginRequest request,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ITokenService tokenService,
            IRefreshTokenService refreshTokenService,
            IAuthCookieService cookies) =>
        {
            var user = await userManager.FindByEmailAsync(request.Email);
            if (user is null)
                return Results.Unauthorized();

            var passwordCheck = await signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: false);

            if (!passwordCheck.Succeeded)
                return Results.Unauthorized();

            var roles = (await userManager.GetRolesAsync(user)).ToArray();
            var token = tokenService.CreateAccessToken(user, roles);
            var refreshToken = await refreshTokenService.IssueAsync(
                user,
                context.Connection.RemoteIpAddress?.ToString(),
                context.RequestAborted);

            cookies.SetRefreshToken(context, refreshToken);

            return Results.Ok(new LoginResponse(token, user.DisplayName, roles));
        })
        .WithName("Login")
        .Produces<LoginResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .WithSummary("Sign in")
        .WithDescription("Authenticates a customer or admin and returns a JWT.");
    }
}
