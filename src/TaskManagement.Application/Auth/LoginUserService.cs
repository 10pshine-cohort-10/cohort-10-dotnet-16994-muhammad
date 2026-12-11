using Microsoft.Extensions.Logging;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Auth;

public sealed class LoginUserService(
    IUserAuthenticator userAuthenticator,
    ITokenIssuer tokenIssuer,
    ILogger<LoginUserService> logger) : ILoginUserService
{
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
        var expiresInSeconds = (int)Math.Max(
            0,
            Math.Round((token.ExpiresAt - DateTimeOffset.UtcNow).TotalSeconds));

        logger.LogInformation(
            "User logged in {UserId} {Email}",
            user.Id,
            user.Email);

        return new LoginUserResult(token.Value, expiresInSeconds);
    }
}
