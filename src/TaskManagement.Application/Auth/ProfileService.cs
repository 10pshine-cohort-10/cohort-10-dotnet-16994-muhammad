using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Auth;

public sealed class ProfileService(
    ICurrentUserAccessor currentUserAccessor,
    IUserDirectory userDirectory) : IProfileService
{
    public async Task<UserProfile> GetCurrentProfileAsync(
        CancellationToken cancellationToken = default)
    {
        if (currentUserAccessor.UserId is not Guid userId)
        {
            throw new UnauthorizedException();
        }

        var profile = await userDirectory.GetByIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            throw new UnauthorizedException();
        }

        return profile;
    }
}
