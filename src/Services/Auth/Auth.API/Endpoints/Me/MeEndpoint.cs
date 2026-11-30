using System.Security.Claims;

namespace Auth.API.Endpoints.Me;

public record MeResponse(Guid UserId, string? Email, string DisplayName, IReadOnlyCollection<string> Roles);

public class MeEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/auth/me", async (
            ClaimsPrincipal principal,
            UserManager<ApplicationUser> userManager) =>
        {
            if (!principal.TryGetUserId(out var userId))
                return Results.Unauthorized();

            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null)
                return Results.Unauthorized();

            var roles = (await userManager.GetRolesAsync(user)).ToArray();
            return Results.Ok(new MeResponse(userId, user.Email, user.DisplayName, roles));
        })
        .RequireAuthorization(AuthPolicies.AuthenticatedUser)
        .WithName("Me")
        .Produces<MeResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .WithSummary("Current user")
        .WithDescription("Returns the identity represented by the supplied JWT.");
    }
}
