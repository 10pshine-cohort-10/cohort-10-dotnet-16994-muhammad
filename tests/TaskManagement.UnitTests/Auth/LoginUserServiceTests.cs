using Microsoft.Extensions.Logging.Abstractions;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.UnitTests.Auth;

public class LoginUserServiceTests
{
    [Fact]
    public async Task Login_returns_access_token_for_valid_credentials()
    {
        var authenticator = new FakeAuthenticator(
            new AuthenticatedUser(
                Guid.NewGuid(),
                "ada@anjaam.test",
                "Ada",
                ["User"]));
        var issuer = new FakeTokenIssuer();
        var service = new LoginUserService(
            authenticator,
            issuer,
            NullLogger<LoginUserService>.Instance);

        var result = await service.LoginAsync(
            new LoginUserRequest("ada@anjaam.test", "Passw0rd!"));

        Assert.Equal("test-token", result.AccessToken);
        Assert.Equal(LoginUserService.AccessTokenLifetimeSeconds, result.ExpiresInSeconds);
        Assert.Equal("ada@anjaam.test", authenticator.LastEmail);
        Assert.NotNull(issuer.LastUser);
    }

    [Fact]
    public async Task Login_rejects_bad_credentials()
    {
        var service = new LoginUserService(
            new FakeAuthenticator(null),
            new FakeTokenIssuer(),
            NullLogger<LoginUserService>.Instance);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.LoginAsync(new LoginUserRequest("ada@anjaam.test", "wrong")));
    }

    [Fact]
    public async Task Login_rejects_missing_email_or_password()
    {
        var service = new LoginUserService(
            new FakeAuthenticator(null),
            new FakeTokenIssuer(),
            NullLogger<LoginUserService>.Instance);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.LoginAsync(new LoginUserRequest(" ", "")));
    }

    private sealed class FakeAuthenticator(AuthenticatedUser? user) : IUserAuthenticator
    {
        public string? LastEmail { get; private set; }

        public Task<AuthenticatedUser?> ValidateCredentialsAsync(
            string email,
            string password,
            CancellationToken cancellationToken = default)
        {
            LastEmail = email;
            _ = password;
            return Task.FromResult(user);
        }
    }

    private sealed class FakeTokenIssuer : ITokenIssuer
    {
        public AuthenticatedUser? LastUser { get; private set; }

        public AccessToken CreateAccessToken(AuthenticatedUser user)
        {
            LastUser = user;
            return new AccessToken("test-token", DateTimeOffset.UtcNow.AddHours(1));
        }
    }
}
