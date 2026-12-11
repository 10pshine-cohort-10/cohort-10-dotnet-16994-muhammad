namespace TaskManagement.Application.Auth;

public interface ILoginUserService
{
    Task<LoginUserResult> LoginAsync(
        LoginUserRequest request,
        CancellationToken cancellationToken = default);
}
