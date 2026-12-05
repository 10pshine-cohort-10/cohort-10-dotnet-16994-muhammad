using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Auth;

public sealed class AccountListService(
    ICurrentUserAccessor currentUserAccessor,
    IUserDirectory userDirectory) : IAccountListService
{
    public async Task<IReadOnlyList<AccountSummary>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        if (!currentUserAccessor.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException();
        }

        return await userDirectory.ListAccountsAsync(cancellationToken);
    }
}
