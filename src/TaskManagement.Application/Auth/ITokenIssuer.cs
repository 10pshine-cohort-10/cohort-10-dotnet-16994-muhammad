namespace TaskManagement.Application.Auth;

public interface ITokenIssuer
{
    AccessToken CreateAccessToken(AuthenticatedUser user);
}
