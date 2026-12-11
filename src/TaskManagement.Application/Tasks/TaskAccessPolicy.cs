using TaskManagement.Application.Auth;

namespace TaskManagement.Application.Tasks;

public sealed class TaskAccessPolicy(ICurrentUserAccessor currentUserAccessor) : ITaskAccessPolicy
{
    public bool CanAssignTo(Guid assigneeId)
    {
        if (currentUserAccessor.IsInRole(RoleNames.Admin))
        {
            return true;
        }

        return currentUserAccessor.UserId == assigneeId;
    }

    public bool CanAccess(Guid assigneeId)
    {
        if (currentUserAccessor.IsInRole(RoleNames.Admin))
        {
            return true;
        }

        return currentUserAccessor.UserId == assigneeId;
    }
}
