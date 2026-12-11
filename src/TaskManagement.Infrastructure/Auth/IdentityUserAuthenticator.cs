using Microsoft.AspNetCore.Identity;
using TaskManagement.Application.Auth;
using TaskManagement.Infrastructure.Identity;

namespace TaskManagement.Infrastructure.Auth;

public sealed class IdentityUserAuthenticator(
    UserManager<ApplicationUser> userManager) : IUserAuthenticator
{
    public async Task<AuthenticatedUser?> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return null;
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        var valid = await userManager.CheckPasswordAsync(user, password);
        if (!valid)
        {
            await userManager.AccessFailedAsync(user);
            return null;
        }

        await userManager.ResetAccessFailedCountAsync(user);

        var roles = await userManager.GetRolesAsync(user);
        return new AuthenticatedUser(
            user.Id,
            user.Email!,
            user.DisplayName,
            roles.ToArray());
    }
}
