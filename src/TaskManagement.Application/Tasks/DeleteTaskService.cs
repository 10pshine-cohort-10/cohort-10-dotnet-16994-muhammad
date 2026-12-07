using Microsoft.Extensions.Logging;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Tasks;

public sealed class DeleteTaskService(
    ICurrentUserAccessor currentUserAccessor,
    ITaskAccessPolicy taskAccessPolicy,
    ITaskRepository taskRepository,
    ILogger<DeleteTaskService> logger) : IDeleteTaskService
{
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var actorId = currentUserAccessor.UserId
            ?? throw new UnauthorizedException();

        var task = await taskRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (task is null || !taskAccessPolicy.CanAccess(task.AssigneeId))
        {
            throw new NotFoundException();
        }

        task.IsActive = false;
        task.DeletedAt = DateTime.UtcNow;

        await taskRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Task deleted {TaskId} by {ActorId}",
            task.Id,
            actorId);
    }
}
