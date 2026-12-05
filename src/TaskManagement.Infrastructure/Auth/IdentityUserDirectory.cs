using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Auth;
using TaskManagement.Infrastructure.Identity;

namespace TaskManagement.Infrastructure.Auth;

public sealed class IdentityUserDirectory(
    UserManager<ApplicationUser> userManager) : IUserDirectory
{
    public async Task<UserProfile?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        return new UserProfile(
            user.Id,
            user.DisplayName,
            user.Email!,
            RoleNames.ResolvePrimaryRole(roles));
    }

    public async Task<IReadOnlyList<AccountSummary>> ListAccountsAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await userManager.Users
            .AsNoTracking()
            .OrderBy(user => user.DisplayName)
            .ToListAsync(cancellationToken);

        var accounts = new List<AccountSummary>(users.Count);
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            accounts.Add(new AccountSummary(
                user.Id,
                user.DisplayName,
                user.Email!,
                RoleNames.ResolvePrimaryRole(roles)));
        }

        return accounts;
    }
}
