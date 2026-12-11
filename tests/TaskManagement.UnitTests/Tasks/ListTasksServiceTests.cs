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
    private static readonly Guid OtherCategoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");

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

        var result = await service.ListAsync(new ListTasksQuery());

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

        var result = await service.ListAsync(new ListTasksQuery());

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

        var titles = (await service.ListAsync(new ListTasksQuery())).Items.Select(item => item.Title).ToList();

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

        var page1 = await service.ListAsync(new ListTasksQuery(Page: 1));
        var page2 = await service.ListAsync(new ListTasksQuery(Page: 2));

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

        var result = await service.ListAsync(new ListTasksQuery(Page: 0));

        Assert.Equal(1, result.Page);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task List_rejects_page_that_would_overflow_skip()
    {
        var userId = Guid.NewGuid();
        var service = new ListTasksService(
            new FakeCurrentUser(userId, isAdmin: false),
            new FakeTaskRepository([CreateTask("Only", userId, dueDate: null)]));

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            service.ListAsync(new ListTasksQuery(Page: 107374184)));

        Assert.Contains("Page", ex.Errors.Keys);
    }

    [Fact]
    public async Task List_throws_when_not_signed_in()
    {
        var service = new ListTasksService(
            new FakeCurrentUser(null, isAdmin: false),
            new FakeTaskRepository([]));

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.ListAsync(new ListTasksQuery()));
    }

    [Fact]
    public async Task List_searches_title_and_description()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository(
        [
            CreateTask("Ship MVP", userId, dueDate: null, description: "Backend work"),
            CreateTask("Write docs", userId, dueDate: null, description: "Ship notes"),
            CreateTask("Unrelated", userId, dueDate: null, description: "Other")
        ]);
        var service = new ListTasksService(new FakeCurrentUser(userId, isAdmin: false), repository);

        var result = await service.ListAsync(new ListTasksQuery(Search: "ship"));

        Assert.Equal(2, result.TotalCount);
        Assert.Contains(result.Items, item => item.Title == "Ship MVP");
        Assert.Contains(result.Items, item => item.Title == "Write docs");
    }

    [Fact]
    public async Task List_filters_by_status_priority_and_category()
    {
        var userId = Guid.NewGuid();
        var matching = CreateTask("Match", userId, dueDate: null,
            status: DomainTaskStatus.InProgress,
            priority: TaskPriority.High,
            categoryId: OtherCategoryId);
        var wrongStatus = CreateTask("Wrong status", userId, dueDate: null,
            status: DomainTaskStatus.Pending,
            priority: TaskPriority.High,
            categoryId: OtherCategoryId);
        var wrongPriority = CreateTask("Wrong priority", userId, dueDate: null,
            status: DomainTaskStatus.InProgress,
            priority: TaskPriority.Low,
            categoryId: OtherCategoryId);
        var wrongCategory = CreateTask("Wrong category", userId, dueDate: null,
            status: DomainTaskStatus.InProgress,
            priority: TaskPriority.High,
            categoryId: CategoryId);
        var service = new ListTasksService(
            new FakeCurrentUser(userId, isAdmin: false),
            new FakeTaskRepository([matching, wrongStatus, wrongPriority, wrongCategory]));

        var result = await service.ListAsync(new ListTasksQuery(
            Status: DomainTaskStatus.InProgress,
            Priority: TaskPriority.High,
            CategoryId: OtherCategoryId));

        Assert.Single(result.Items);
        Assert.Equal("Match", result.Items[0].Title);
    }

    [Fact]
    public async Task List_filters_by_due_date_range_and_excludes_missing_due_dates()
    {
        var userId = Guid.NewGuid();
        var from = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 3, 31, 0, 0, 0, DateTimeKind.Utc);
        var repository = new FakeTaskRepository(
        [
            CreateTask("In range", userId, dueDate: new DateTime(2026, 3, 15, 0, 0, 0, DateTimeKind.Utc)),
            CreateTask("Too early", userId, dueDate: new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateTask("Too late", userId, dueDate: new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateTask("No due", userId, dueDate: null)
        ]);
        var service = new ListTasksService(new FakeCurrentUser(userId, isAdmin: false), repository);

        var result = await service.ListAsync(new ListTasksQuery(DueDateFrom: from, DueDateTo: to));

        Assert.Single(result.Items);
        Assert.Equal("In range", result.Items[0].Title);
    }

    [Fact]
    public async Task List_forbids_user_filtering_by_assignee()
    {
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var service = new ListTasksService(
            new FakeCurrentUser(userId, isAdmin: false),
            new FakeTaskRepository([CreateTask("Mine", userId, dueDate: null)]));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ListAsync(new ListTasksQuery(AssigneeId: otherId)));
    }

    [Fact]
    public async Task List_allows_admin_to_filter_by_assignee()
    {
        var adminId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var repository = new FakeTaskRepository(
        [
            CreateTask("Target", userId, dueDate: null),
            CreateTask("Other", otherId, dueDate: null),
            CreateTask("Admin own", adminId, dueDate: null)
        ]);
        var service = new ListTasksService(new FakeCurrentUser(adminId, isAdmin: true), repository);

        var result = await service.ListAsync(new ListTasksQuery(AssigneeId: userId));

        Assert.Single(result.Items);
        Assert.Equal("Target", result.Items[0].Title);
        Assert.Equal(userId, result.Items[0].AssigneeId);
    }

    private static TaskItem CreateTask(
        string title,
        Guid assigneeId,
        DateTime? dueDate,
        string? description = null,
        DomainTaskStatus status = DomainTaskStatus.Pending,
        TaskPriority priority = TaskPriority.Medium,
        Guid? categoryId = null)
    {
        var now = DateTime.UtcNow;
        return new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = description,
            DueDate = dueDate,
            Status = status,
            Priority = priority,
            CategoryId = categoryId ?? CategoryId,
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

            if (!string.IsNullOrWhiteSpace(filters.Search))
            {
                var term = filters.Search.Trim();
                query = query.Where(task =>
                    task.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (task.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            if (filters.Status is { } status)
            {
                query = query.Where(task => task.Status == status);
            }

            if (filters.Priority is { } priority)
            {
                query = query.Where(task => task.Priority == priority);
            }

            if (filters.CategoryId is { } categoryId)
            {
                query = query.Where(task => task.CategoryId == categoryId);
            }

            if (filters.DueDateFrom is not null || filters.DueDateTo is not null)
            {
                query = query.Where(task => task.DueDate != null);
                if (filters.DueDateFrom is { } from)
                {
                    query = query.Where(task => task.DueDate >= from);
                }

                if (filters.DueDateTo is { } to)
                {
                    query = query.Where(task => task.DueDate <= to);
                }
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
