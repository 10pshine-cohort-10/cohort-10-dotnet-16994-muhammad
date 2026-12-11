using Microsoft.Extensions.Logging.Abstractions;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.UnitTests.Auth;

public class RegisterUserServiceTests
{
    [Fact]
    public async Task Register_succeeds_for_valid_request()
    {
        var writer = new FakeUserAccountWriter();
        var service = new RegisterUserService(writer, NullLogger<RegisterUserService>.Instance);

        var result = await service.RegisterAsync(
            new RegisterUserRequest("Ada Lovelace", "ada@anjaam.test", "Passw0rd!"));

        Assert.Equal("ada@anjaam.test", result.Email);
        Assert.Equal("Ada Lovelace", result.DisplayName);
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(DbSeederUserRole.User, writer.LastAssignedRole);
    }

    [Fact]
    public async Task Register_rejects_duplicate_email()
    {
        var writer = new FakeUserAccountWriter();
        writer.Existing.Add(new UserAccount(Guid.NewGuid(), "ada@anjaam.test", "Ada"));
        var service = new RegisterUserService(writer, NullLogger<RegisterUserService>.Instance);

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.RegisterAsync(new RegisterUserRequest("Ada", "ada@anjaam.test", "Passw0rd!")));

        Assert.True(exception.Errors.ContainsKey("Email"));
    }

    [Fact]
    public async Task Register_rejects_weak_password()
    {
        var service = new RegisterUserService(
            new FakeUserAccountWriter(),
            NullLogger<RegisterUserService>.Instance);

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.RegisterAsync(new RegisterUserRequest("Ada", "ada@anjaam.test", "password")));

        Assert.True(exception.Errors.ContainsKey("Password"));
    }

    [Fact]
    public async Task Register_rejects_missing_name_and_email()
    {
        var service = new RegisterUserService(
            new FakeUserAccountWriter(),
            NullLogger<RegisterUserService>.Instance);

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.RegisterAsync(new RegisterUserRequest("  ", " ", "Passw0rd!")));

        Assert.True(exception.Errors.ContainsKey("FullName"));
        Assert.True(exception.Errors.ContainsKey("Email"));
    }

    [Fact]
    public async Task Register_rejects_oversized_full_name()
    {
        var service = new RegisterUserService(
            new FakeUserAccountWriter(),
            NullLogger<RegisterUserService>.Instance);
        var oversized = new string('A', RegisterUserService.MaxFullNameLength + 1);

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.RegisterAsync(new RegisterUserRequest(oversized, "ada@anjaam.test", "Passw0rd!")));

        Assert.True(exception.Errors.ContainsKey("FullName"));
    }

    private sealed class FakeUserAccountWriter : IUserAccountWriter
    {
        public List<UserAccount> Existing { get; } = [];

        public string? LastAssignedRole { get; private set; }

        public Task<UserAccount?> FindByEmailAsync(
            string email,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                Existing.FirstOrDefault(account =>
                    string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase)));
        }

        public Task<UserAccount> CreateUserAsync(
            string email,
            string displayName,
            string password,
            CancellationToken cancellationToken = default)
        {
            // Password is accepted by the writer but never stored on the fake account.
            _ = password;
            LastAssignedRole = DbSeederUserRole.User;
            var account = new UserAccount(Guid.NewGuid(), email, displayName);
            Existing.Add(account);
            return Task.FromResult(account);
        }
    }

    private static class DbSeederUserRole
    {
        public const string User = "User";
    }
}
