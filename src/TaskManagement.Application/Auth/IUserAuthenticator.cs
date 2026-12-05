namespace TaskManagement.Application.Auth;

public interface IUserAuthenticator
{
    Task<AuthenticatedUser?> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);
}
