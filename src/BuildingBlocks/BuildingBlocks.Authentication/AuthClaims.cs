namespace BuildingBlocks.Authentication;

public static class AuthClaims
{
    public const string UserId = "sub";
    public const string CustomerId = "customer_id";
    public const string Email = "email";
    public const string UserName = "preferred_username";
    public const string Role = "role";
}

public static class AuthRoles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}

public static class AuthPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string CustomerOnly = "CustomerOnly";
    public const string AuthenticatedUser = "AuthenticatedUser";
}
