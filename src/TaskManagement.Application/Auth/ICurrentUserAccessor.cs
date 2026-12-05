namespace TaskManagement.Application.Auth;

public interface ICurrentUserAccessor
{
    Guid? UserId { get; }

    bool IsInRole(string role);
}
