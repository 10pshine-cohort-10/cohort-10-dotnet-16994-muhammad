using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Tasks;

public sealed class ListTasksService(
    ICurrentUserAccessor currentUserAccessor,
    ITaskRepository taskRepository) : IListTasksService
{
    public const int PageSize = 20;

    public async Task<TaskListResult> ListAsync(
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUserAccessor.UserId
            ?? throw new UnauthorizedException();

        var safePage = page < 1 ? 1 : page;
        var skip = (safePage - 1) * PageSize;

        Guid? assigneeFilter = currentUserAccessor.IsInRole(RoleNames.Admin)
            ? null
            : userId;

        var (items, totalCount) = await taskRepository.ListVisibleAsync(
            assigneeFilter,
            skip,
            PageSize,
            cancellationToken);

        var summaries = items
            .Select(task => new TaskSummary(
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
                task.UpdatedAt))
            .ToList();

        return new TaskListResult(summaries, safePage, PageSize, totalCount);
    }
}
