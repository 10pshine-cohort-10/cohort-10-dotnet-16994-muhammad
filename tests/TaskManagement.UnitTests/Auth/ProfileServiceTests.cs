using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.UnitTests.Auth;

public class ProfileServiceTests
{
    [Fact]
    public async Task GetCurrentProfile_returns_mapped_fields()
    {
        var userId = Guid.NewGuid();
        var accessor = new FakeCurrentUser(userId, isAdmin: false);
        var directory = new FakeDirectory(
            new UserProfile(userId, "Ada Lovelace", "ada@anjaam.test", RoleNames.User));
        var service = new ProfileService(accessor, directory);

        var profile = await service.GetCurrentProfileAsync();

        Assert.Equal(userId, profile.Id);
        Assert.Equal("Ada Lovelace", profile.DisplayName);
        Assert.Equal("ada@anjaam.test", profile.Email);
        Assert.Equal(RoleNames.User, profile.Role);
    }

    [Fact]
    public async Task GetCurrentProfile_throws_when_not_signed_in()
    {
        var service = new ProfileService(
            new FakeCurrentUser(null, isAdmin: false),
            new FakeDirectory(null));

        await Assert.ThrowsAsync<UnauthorizedException>(() => service.GetCurrentProfileAsync());
    }

    private sealed class FakeCurrentUser(Guid? userId, bool isAdmin) : ICurrentUserAccessor
    {
        public Guid? UserId => userId;

        public bool IsInRole(string role) =>
            isAdmin && string.Equals(role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FakeDirectory(UserProfile? profile) : IUserDirectory
    {
        public Task<UserProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(profile is not null && profile.Id == id ? profile : null);

        public Task<IReadOnlyList<AccountSummary>> ListAccountsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AccountSummary>>([]);
    }
}
