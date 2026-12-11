using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.UnitTests.Auth;

public class AccountListServiceTests
{
    [Fact]
    public async Task List_returns_accounts_for_admin()
    {
        var accounts = new List<AccountSummary>
        {
            new(Guid.NewGuid(), "Ada", "ada@anjaam.test", RoleNames.User),
            new(Guid.NewGuid(), "Local Admin", "admin@anjaam.test", RoleNames.Admin)
        };
        var service = new AccountListService(
            new FakeCurrentUser(Guid.NewGuid(), isAdmin: true),
            new FakeDirectory(accounts));

        var result = await service.ListAsync();

        Assert.Equal(2, result.Count);
        Assert.Contains(result, account => account.Email == "admin@anjaam.test");
    }

    [Fact]
    public async Task List_throws_forbidden_for_regular_user()
    {
        var service = new AccountListService(
            new FakeCurrentUser(Guid.NewGuid(), isAdmin: false),
            new FakeDirectory([]));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.ListAsync());
    }

    private sealed class FakeCurrentUser(Guid? userId, bool isAdmin) : ICurrentUserAccessor
    {
        public Guid? UserId => userId;

        public bool IsInRole(string role) =>
            isAdmin && string.Equals(role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FakeDirectory(IReadOnlyList<AccountSummary> accounts) : IUserDirectory
    {
        public Task<UserProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<UserProfile?>(null);

        public Task<IReadOnlyList<AccountSummary>> ListAccountsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(accounts);
    }
}
