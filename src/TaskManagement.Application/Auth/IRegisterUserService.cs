namespace TaskManagement.Application.Auth;

public interface IRegisterUserService
{
    Task<RegisterUserResult> RegisterAsync(
        RegisterUserRequest request,
        CancellationToken cancellationToken = default);
}
