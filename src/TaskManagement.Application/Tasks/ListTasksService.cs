using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Tasks;

public sealed class ListTasksService(
    ICurrentUserAccessor currentUserAccessor,
    ITaskRepository taskRepository) : IListTasksService
{
    public const int PageSize = 20;

    public async Task<TaskListResult> ListAsync(
        ListTasksQuery query,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUserAccessor.UserId
            ?? throw new UnauthorizedException();

        var isAdmin = currentUserAccessor.IsInRole(RoleNames.Admin);

        if (query.AssigneeId is not null && !isAdmin)
        {
            throw new ForbiddenException();
        }

        if (query.Page > 1)
        {
            // Reject pages that would overflow skip arithmetic or exceed int Skip bounds.
            var maxPage = (int.MaxValue / PageSize) + 1;
            if (query.Page > maxPage ||
                (long)(query.Page - 1) * PageSize > int.MaxValue)
            {
                throw new ValidationException(new Dictionary<string, string[]>
                {
                    ["Page"] = ["Page is out of range."]
                });
            }
        }

        var safePage = query.Page < 1 ? 1 : query.Page;
        var skip = (safePage - 1) * PageSize;

        Guid? visibilityAssigneeId = isAdmin
            ? query.AssigneeId
            : userId;

        var filters = new TaskListFilters(
            query.Search,
            query.Status,
            query.Priority,
            query.CategoryId,
            query.DueDateFrom,
            query.DueDateTo);

        var (items, totalCount) = await taskRepository.ListVisibleAsync(
            visibilityAssigneeId,
            filters,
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
