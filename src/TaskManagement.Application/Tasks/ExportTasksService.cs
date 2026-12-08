using System.Text;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Categories;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Tasks;

public sealed class ExportTasksService(
    ICurrentUserAccessor currentUserAccessor,
    ITaskRepository taskRepository,
    ICategoryReadService categoryReadService,
    IUserDirectory userDirectory) : IExportTasksService
{
    public async Task<ExportTasksResult> ExportAsync(
        ExportTasksQuery query,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUserAccessor.UserId
            ?? throw new UnauthorizedException();

        var isAdmin = currentUserAccessor.IsInRole(RoleNames.Admin);

        if (query.AssigneeId is not null && !isAdmin)
        {
            throw new ForbiddenException();
        }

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
            skip: 0,
            take: TaskCsvLimits.MaxExportRows + 1,
            cancellationToken);

        if (totalCount > TaskCsvLimits.MaxExportRows || items.Count > TaskCsvLimits.MaxExportRows)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["Export"] =
                [
                    $"Export is limited to {TaskCsvLimits.MaxExportRows} tasks. Narrow the filters and try again."
                ]
            });
        }

        var categories = await categoryReadService.GetAllAsync(cancellationToken);
        var categoryNames = categories.ToDictionary(category => category.Id, category => category.Name);

        var assigneeIds = items.Select(task => task.AssigneeId).Distinct().ToList();
        var assigneeEmails = new Dictionary<Guid, string>();
        foreach (var assigneeId in assigneeIds)
        {
            var profile = await userDirectory.GetByIdAsync(assigneeId, cancellationToken);
            if (profile is not null)
            {
                assigneeEmails[assigneeId] = profile.Email;
            }
        }

        var csv = TaskCsvFormatter.Build(items, categoryNames, assigneeEmails);
        return new ExportTasksResult(
            Encoding.UTF8.GetBytes(csv),
            TaskCsvFormatter.ContentType,
            TaskCsvFormatter.FileName);
    }
}
