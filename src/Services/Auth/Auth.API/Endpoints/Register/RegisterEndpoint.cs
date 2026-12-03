namespace Auth.API.Endpoints.Register;

public record RegisterRequest(string Email, string Password, string? DisplayName);
public record RegisterResponse(AuthTokenResult Token);

public class RegisterEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/register", async (
            HttpContext context,
            RegisterRequest request,
            UserManager<ApplicationUser> userManager,
            ITokenService tokenService,
            IRefreshTokenService refreshTokenService,
            IAuthCookieService cookies) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return Results.BadRequest(new { Message = "Email and password are required." });

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = request.Email,
                Email = request.Email,
                EmailConfirmed = true,
                DisplayName = string.IsNullOrWhiteSpace(request.DisplayName)
                    ? request.Email
                    : request.DisplayName
            };
            user.CustomerId = user.Id;

            var created = await userManager.CreateAsync(user, request.Password);
            if (!created.Succeeded)
                return Results.BadRequest(new { Errors = created.Errors.Select(error => error.Description) });

            var roleResult = await userManager.AddToRoleAsync(user, AuthRoles.Customer);
            if (!roleResult.Succeeded)
                return Results.BadRequest(new { Errors = roleResult.Errors.Select(error => error.Description) });

            var token = tokenService.CreateAccessToken(user, new[] { AuthRoles.Customer });
            var refreshToken = await refreshTokenService.IssueAsync(
                user,
                context.Connection.RemoteIpAddress?.ToString(),
                context.RequestAborted);

            cookies.SetRefreshToken(context, refreshToken);

            return Results.Ok(new RegisterResponse(token));
        })
        .WithName("Register")
        .Produces<RegisterResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithSummary("Register a customer")
        .WithDescription("Creates a user with the Customer role and returns a JWT.");
    }
}
