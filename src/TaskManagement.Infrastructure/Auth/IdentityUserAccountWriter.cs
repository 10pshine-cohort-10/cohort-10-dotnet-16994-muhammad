using Microsoft.AspNetCore.Identity;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.Infrastructure.Persistence.Seed;

namespace TaskManagement.Infrastructure.Auth;

public sealed class IdentityUserAccountWriter(
    UserManager<ApplicationUser> userManager) : IUserAccountWriter
{
    public async Task<UserAccount?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return null;
        }

        return new UserAccount(user.Id, user.Email!, user.DisplayName);
    }

    public async Task<UserAccount> CreateUserAsync(
        string email,
        string displayName,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = displayName
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            throw new ValidationException(ToFieldErrors(createResult.Errors));
        }

        var roleResult = await userManager.AddToRoleAsync(user, DbSeeder.UserRoleName);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to assign User role: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }

        return new UserAccount(user.Id, user.Email!, user.DisplayName);
    }

    private static Dictionary<string, string[]> ToFieldErrors(IEnumerable<IdentityError> identityErrors)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        foreach (var error in identityErrors)
        {
            var key = error.Code.Contains("Password", StringComparison.OrdinalIgnoreCase)
                ? "Password"
                : error.Code.Contains("Email", StringComparison.OrdinalIgnoreCase) ||
                  error.Code.Contains("UserName", StringComparison.OrdinalIgnoreCase)
                    ? "Email"
                    : "Identity";

            if (errors.TryGetValue(key, out var existing))
            {
                errors[key] = existing.Append(error.Description).ToArray();
            }
            else
            {
                errors[key] = [error.Description];
            }
        }

        return errors;
    }
}
