using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Infrastructure.Persistence;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Infrastructure.Tasks;

public sealed class TaskRepository(AppDbContext dbContext) : ITaskRepository
{
    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        dbContext.Tasks.Add(task);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks.AsNoTracking()
            .FirstOrDefaultAsync(task => task.Id == id, cancellationToken);
    }

    public async Task<TaskItem?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .FirstOrDefaultAsync(task => task.Id == id, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> ListVisibleAsync(
        Guid? assigneeFilter,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Tasks.AsNoTracking();

        if (assigneeFilter is { } assigneeId)
        {
            query = query.Where(task => task.AssigneeId == assigneeId);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(task => task.DueDate.HasValue)
            .ThenBy(task => task.DueDate)
            .ThenBy(task => task.Title)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TaskStatusCounts> CountVisibleByStatusAsync(
        Guid? assigneeFilter,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Tasks.AsNoTracking();

        if (assigneeFilter is { } assigneeId)
        {
            query = query.Where(task => task.AssigneeId == assigneeId);
        }

        var groups = await query
            .GroupBy(task => task.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var pending = groups.FirstOrDefault(group => group.Status == DomainTaskStatus.Pending)?.Count ?? 0;
        var inProgress = groups.FirstOrDefault(group => group.Status == DomainTaskStatus.InProgress)?.Count ?? 0;
        var completed = groups.FirstOrDefault(group => group.Status == DomainTaskStatus.Completed)?.Count ?? 0;

        return new TaskStatusCounts(pending, inProgress, completed);
    }
}
