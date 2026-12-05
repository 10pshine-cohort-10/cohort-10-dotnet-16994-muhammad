namespace TaskManagement.Application.Auth;

public interface IProfileService
{
    Task<UserProfile> GetCurrentProfileAsync(CancellationToken cancellationToken = default);
}
