using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.UnitTests.Tasks;

public class CountTasksServiceTests
{
    private static readonly Guid CategoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task Count_returns_zeros_when_empty()
    {
        var userId = Guid.NewGuid();
        var service = CreateService(userId, isAdmin: false, new FakeTaskRepository([]));

        var result = await service.CountAsync();

        Assert.Equal(0, result.Pending);
        Assert.Equal(0, result.InProgress);
        Assert.Equal(0, result.Completed);
    }

    [Fact]
    public async Task Count_returns_only_own_tasks_for_user()
    {
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var repository = new FakeTaskRepository(
        [
            CreateTask(userId, DomainTaskStatus.Pending),
            CreateTask(userId, DomainTaskStatus.Pending),
            CreateTask(userId, DomainTaskStatus.InProgress),
            CreateTask(userId, DomainTaskStatus.Completed),
            CreateTask(otherId, DomainTaskStatus.Pending),
            CreateTask(otherId, DomainTaskStatus.Completed)
        ]);
        var service = CreateService(userId, isAdmin: false, repository);

        var result = await service.CountAsync();

        Assert.Equal(2, result.Pending);
        Assert.Equal(1, result.InProgress);
        Assert.Equal(1, result.Completed);
    }

    [Fact]
    public async Task Count_returns_all_tasks_for_admin()
    {
        var adminId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository(
        [
            CreateTask(adminId, DomainTaskStatus.Pending),
            CreateTask(userId, DomainTaskStatus.InProgress),
            CreateTask(userId, DomainTaskStatus.Completed),
            CreateTask(userId, DomainTaskStatus.Completed)
        ]);
        var service = CreateService(adminId, isAdmin: true, repository);

        var result = await service.CountAsync();

        Assert.Equal(1, result.Pending);
        Assert.Equal(1, result.InProgress);
        Assert.Equal(2, result.Completed);
    }

    [Fact]
    public async Task Count_excludes_soft_deleted_tasks()
    {
        var userId = Guid.NewGuid();
        var active = CreateTask(userId, DomainTaskStatus.Pending);
        var deleted = CreateTask(userId, DomainTaskStatus.Completed);
        deleted.IsActive = false;
        deleted.DeletedAt = DateTime.UtcNow;
        var service = CreateService(userId, isAdmin: false, new FakeTaskRepository([active, deleted]));

        var result = await service.CountAsync();

        Assert.Equal(1, result.Pending);
        Assert.Equal(0, result.InProgress);
        Assert.Equal(0, result.Completed);
    }

    [Fact]
    public async Task Count_throws_when_not_signed_in()
    {
        var service = CreateService(null, isAdmin: false, new FakeTaskRepository([]));

        await Assert.ThrowsAsync<UnauthorizedException>(() => service.CountAsync());
    }

    private static CountTasksService CreateService(
        Guid? userId,
        bool isAdmin,
        FakeTaskRepository repository)
    {
        return new CountTasksService(
            new FakeCurrentUser(userId, isAdmin),
            repository);
    }

    private static TaskItem CreateTask(Guid assigneeId, DomainTaskStatus status)
    {
        var now = DateTime.UtcNow;
        return new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = status.ToString(),
            Description = null,
            DueDate = null,
            Status = status,
            Priority = TaskPriority.Medium,
            CategoryId = CategoryId,
            AssigneeId = assigneeId,
            CreatorId = assigneeId,
            CreatedAt = now,
            UpdatedAt = now,
            IsActive = true
        };
    }

    private sealed class FakeCurrentUser(Guid? userId, bool isAdmin) : ICurrentUserAccessor
    {
        public Guid? UserId => userId;

        public bool IsInRole(string role) =>
            isAdmin && string.Equals(role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FakeTaskRepository(IReadOnlyList<TaskItem> seed) : ITaskRepository
    {
        private readonly List<TaskItem> _items = seed.ToList();

        public Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
        {
            _items.Add(task);
            return Task.CompletedTask;
        }

        public Task AddRangeAsync(
            IReadOnlyList<TaskItem> tasks,
            CancellationToken cancellationToken = default)
        {
            _items.AddRange(tasks);
            return Task.CompletedTask;
        }

        public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(task => task.Id == id && task.IsActive));

        public Task<TaskItem?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            GetByIdAsync(id, cancellationToken);

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> ListVisibleAsync(
            Guid? visibilityAssigneeId,
            TaskListFilters filters,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
        {
            IEnumerable<TaskItem> query = _items.Where(task => task.IsActive);
            if (visibilityAssigneeId is { } assigneeId)
            {
                query = query.Where(task => task.AssigneeId == assigneeId);
            }

            var filtered = query.ToList();
            return Task.FromResult<(IReadOnlyList<TaskItem>, int)>(
                (filtered.Skip(skip).Take(take).ToList(), filtered.Count));
        }

        public Task<TaskStatusCounts> CountVisibleByStatusAsync(
            Guid? assigneeFilter,
            CancellationToken cancellationToken = default)
        {
            IEnumerable<TaskItem> query = _items.Where(task => task.IsActive);
            if (assigneeFilter is { } assigneeId)
            {
                query = query.Where(task => task.AssigneeId == assigneeId);
            }

            var items = query.ToList();
            return Task.FromResult(new TaskStatusCounts(
                items.Count(task => task.Status == DomainTaskStatus.Pending),
                items.Count(task => task.Status == DomainTaskStatus.InProgress),
                items.Count(task => task.Status == DomainTaskStatus.Completed)));
        }
    }
}
