using Microsoft.Extensions.Logging;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Auth;

public sealed class LoginUserService(
    IUserAuthenticator userAuthenticator,
    ITokenIssuer tokenIssuer,
    ILogger<LoginUserService> logger) : ILoginUserService
{
    public const int AccessTokenLifetimeSeconds = 3600;

    public async Task<LoginUserResult> LoginAsync(
        LoginUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email?.Trim() ?? string.Empty;
        var password = request.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new UnauthorizedException();
        }

        var user = await userAuthenticator.ValidateCredentialsAsync(
            email,
            password,
            cancellationToken);

        if (user is null)
        {
            throw new UnauthorizedException();
        }

        var token = tokenIssuer.CreateAccessToken(user);

        logger.LogInformation(
            "User logged in {UserId} {Email}",
            user.Id,
            user.Email);

        return new LoginUserResult(token.Value, AccessTokenLifetimeSeconds);
    }
}
