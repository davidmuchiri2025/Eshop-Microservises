using System.Security.Claims;

namespace BuildingBlocks.Authentication;

public static class CurrentUserExtensions
{
    public static bool TryGetUserId(this ClaimsPrincipal principal, out Guid userId)
    {
        userId = Guid.Empty;
        var value = principal.FindFirst(AuthClaims.UserId)?.Value;
        return Guid.TryParse(value, out userId);
    }

    public static bool TryGetCustomerId(this ClaimsPrincipal principal, out Guid customerId)
    {
        customerId = Guid.Empty;
        var value = principal.FindFirst(AuthClaims.CustomerId)?.Value
                    ?? principal.FindFirst(AuthClaims.UserId)?.Value;

        return Guid.TryParse(value, out customerId);
    }

    public static string GetDisplayName(this ClaimsPrincipal principal)
    {
        return principal.FindFirst(AuthClaims.UserName)?.Value
               ?? principal.FindFirst(AuthClaims.Email)?.Value
               ?? principal.FindFirst(AuthClaims.UserId)?.Value
               ?? "unknown";
    }
}
