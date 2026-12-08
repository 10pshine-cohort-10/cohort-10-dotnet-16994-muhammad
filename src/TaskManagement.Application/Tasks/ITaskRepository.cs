using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Tasks;

public interface ITaskRepository
{
    Task AddAsync(TaskItem task, CancellationToken cancellationToken = default);

    Task AddRangeAsync(IReadOnlyList<TaskItem> tasks, CancellationToken cancellationToken = default);

    Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TaskItem?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> ListVisibleAsync(
        Guid? visibilityAssigneeId,
        TaskListFilters filters,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task<TaskStatusCounts> CountVisibleByStatusAsync(
        Guid? assigneeFilter,
        CancellationToken cancellationToken = default);
}
