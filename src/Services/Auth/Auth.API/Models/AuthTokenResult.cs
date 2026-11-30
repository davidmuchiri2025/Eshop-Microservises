namespace Auth.API.Models;

public sealed record AuthTokenResult(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAt,
    IReadOnlyCollection<string> Roles);
