using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Tasks;

public sealed class CountTasksService(
    ICurrentUserAccessor currentUserAccessor,
    ITaskRepository taskRepository) : ICountTasksService
{
    public async Task<TaskStatusCounts> CountAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUserAccessor.UserId
            ?? throw new UnauthorizedException();

        Guid? assigneeFilter = currentUserAccessor.IsInRole(RoleNames.Admin)
            ? null
            : userId;

        return await taskRepository.CountVisibleByStatusAsync(assigneeFilter, cancellationToken);
    }
}
