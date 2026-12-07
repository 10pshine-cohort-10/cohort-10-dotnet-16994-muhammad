using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.UnitTests.Tasks;

public class ListTasksServiceTests
{
    private static readonly Guid CategoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task List_returns_only_tasks_assigned_to_user()
    {
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var repository = new FakeTaskRepository(
        [
            CreateTask("Mine", userId, dueDate: null),
            CreateTask("Theirs", otherId, dueDate: null)
        ]);
        var service = new ListTasksService(new FakeCurrentUser(userId, isAdmin: false), repository);

        var result = await service.ListAsync();

        Assert.Single(result.Items);
        Assert.Equal("Mine", result.Items[0].Title);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(ListTasksService.PageSize, result.PageSize);
    }

    [Fact]
    public async Task List_returns_all_tasks_for_admin()
    {
        var adminId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository(
        [
            CreateTask("Admin task", adminId, dueDate: null),
            CreateTask("User task", userId, dueDate: null)
        ]);
        var service = new ListTasksService(new FakeCurrentUser(adminId, isAdmin: true), repository);

        var result = await service.ListAsync();

        Assert.Equal(2, result.Items.Count);
        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task List_orders_due_dates_first_soonest_then_title()
    {
        var userId = Guid.NewGuid();
        var later = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var sooner = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var repository = new FakeTaskRepository(
        [
            CreateTask("Zebra", userId, dueDate: null),
            CreateTask("No due Apple", userId, dueDate: null),
            CreateTask("Later due", userId, dueDate: later),
            CreateTask("Sooner due", userId, dueDate: sooner)
        ]);
        var service = new ListTasksService(new FakeCurrentUser(userId, isAdmin: false), repository);

        var titles = (await service.ListAsync()).Items.Select(item => item.Title).ToList();

        Assert.Equal(["Sooner due", "Later due", "No due Apple", "Zebra"], titles);
    }

    [Fact]
    public async Task List_pages_at_twenty()
    {
        var userId = Guid.NewGuid();
        var tasks = Enumerable.Range(1, 25)
            .Select(index => CreateTask($"Task {index:D2}", userId, dueDate: null))
            .ToList();
        var repository = new FakeTaskRepository(tasks);
        var service = new ListTasksService(new FakeCurrentUser(userId, isAdmin: false), repository);

        var page1 = await service.ListAsync(1);
        var page2 = await service.ListAsync(2);

        Assert.Equal(20, page1.Items.Count);
        Assert.Equal(25, page1.TotalCount);
        Assert.Equal(5, page2.Items.Count);
        Assert.Equal(2, page2.Page);
    }

    [Fact]
    public async Task List_clamps_page_below_one_to_one()
    {
        var userId = Guid.NewGuid();
        var service = new ListTasksService(
            new FakeCurrentUser(userId, isAdmin: false),
            new FakeTaskRepository([CreateTask("Only", userId, dueDate: null)]));

        var result = await service.ListAsync(0);

        Assert.Equal(1, result.Page);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task List_throws_when_not_signed_in()
    {
        var service = new ListTasksService(
            new FakeCurrentUser(null, isAdmin: false),
            new FakeTaskRepository([]));

        await Assert.ThrowsAsync<UnauthorizedException>(() => service.ListAsync());
    }

    private static TaskItem CreateTask(string title, Guid assigneeId, DateTime? dueDate)
    {
        var now = DateTime.UtcNow;
        return new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = null,
            DueDate = dueDate,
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

        public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(task => task.Id == id && task.IsActive));

        public Task<TaskItem?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            GetByIdAsync(id, cancellationToken);

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> ListVisibleAsync(
            Guid? assigneeFilter,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
        {
            IEnumerable<TaskItem> query = _items;
            if (assigneeFilter is { } assigneeId)
            {
                query = query.Where(task => task.AssigneeId == assigneeId);
            }

            var filtered = query
                .OrderByDescending(task => task.DueDate.HasValue)
                .ThenBy(task => task.DueDate)
                .ThenBy(task => task.Title)
                .ToList();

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
