using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.UnitTests.Tasks;

public class GetTaskServiceTests
{
    private static readonly Guid CategoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task GetById_returns_visible_task()
    {
        var userId = Guid.NewGuid();
        var task = CreateTask("Mine", userId);
        var accessor = new FakeCurrentUser(userId, isAdmin: false);
        var service = new GetTaskService(
            accessor,
            new TaskAccessPolicy(accessor),
            new FakeTaskRepository([task]));

        var result = await service.GetByIdAsync(task.Id);

        Assert.Equal(task.Id, result.Id);
        Assert.Equal("Mine", result.Title);
        Assert.Equal(userId, result.AssigneeId);
    }

    [Fact]
    public async Task GetById_returns_not_found_for_other_users_task()
    {
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var task = CreateTask("Theirs", otherId);
        var accessor = new FakeCurrentUser(userId, isAdmin: false);
        var service = new GetTaskService(
            accessor,
            new TaskAccessPolicy(accessor),
            new FakeTaskRepository([task]));

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(task.Id));
    }

    [Fact]
    public async Task GetById_returns_not_found_for_missing_id()
    {
        var userId = Guid.NewGuid();
        var accessor = new FakeCurrentUser(userId, isAdmin: false);
        var service = new GetTaskService(
            accessor,
            new TaskAccessPolicy(accessor),
            new FakeTaskRepository([]));

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetById_allows_admin_to_see_any_task()
    {
        var adminId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var task = CreateTask("User task", userId);
        var accessor = new FakeCurrentUser(adminId, isAdmin: true);
        var service = new GetTaskService(
            accessor,
            new TaskAccessPolicy(accessor),
            new FakeTaskRepository([task]));

        var result = await service.GetByIdAsync(task.Id);

        Assert.Equal(task.Id, result.Id);
    }

    [Fact]
    public async Task GetById_throws_when_not_signed_in()
    {
        var service = new GetTaskService(
            new FakeCurrentUser(null, isAdmin: false),
            new TaskAccessPolicy(new FakeCurrentUser(null, isAdmin: false)),
            new FakeTaskRepository([]));

        await Assert.ThrowsAsync<UnauthorizedException>(() => service.GetByIdAsync(Guid.NewGuid()));
    }

    private static TaskItem CreateTask(string title, Guid assigneeId)
    {
        var now = DateTime.UtcNow;
        return new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = null,
            DueDate = null,
            Status = DomainTaskStatus.Pending,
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
