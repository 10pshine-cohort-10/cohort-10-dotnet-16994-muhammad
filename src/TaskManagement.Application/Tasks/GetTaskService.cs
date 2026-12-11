using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Tasks;

public sealed class GetTaskService(
    ICurrentUserAccessor currentUserAccessor,
    ITaskAccessPolicy taskAccessPolicy,
    ITaskRepository taskRepository) : IGetTaskService
{
    public async Task<TaskSummary> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _ = currentUserAccessor.UserId
            ?? throw new UnauthorizedException();

        var task = await taskRepository.GetByIdAsync(id, cancellationToken);
        if (task is null || !taskAccessPolicy.CanAccess(task.AssigneeId))
        {
            throw new NotFoundException();
        }

        return new TaskSummary(
            task.Id,
            task.Title,
            task.Description,
            task.DueDate,
            task.Status,
            task.Priority,
            task.CategoryId,
            task.AssigneeId,
            task.CreatorId,
            task.CreatedAt,
            task.UpdatedAt);
    }
}
