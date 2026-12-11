namespace TaskManagement.Application.Tasks;

public interface ITaskAccessPolicy
{
    bool CanAssignTo(Guid assigneeId);

    bool CanAccess(Guid assigneeId);
}
