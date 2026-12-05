namespace TaskManagement.Application.Auth;

public interface IUserAccountWriter
{
    Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<UserAccount> CreateUserAsync(
        string email,
        string displayName,
        string password,
        CancellationToken cancellationToken = default);
}
