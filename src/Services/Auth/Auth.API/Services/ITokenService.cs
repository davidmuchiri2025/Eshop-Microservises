namespace Auth.API.Services;

public interface ITokenService
{
    AuthTokenResult CreateAccessToken(ApplicationUser user, IReadOnlyCollection<string> roles);
}
