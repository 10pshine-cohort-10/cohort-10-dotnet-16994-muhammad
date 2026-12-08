using System.Text;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Categories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.UnitTests.Tasks;

public class ExportTasksServiceTests
{
    private static readonly Guid WorkCategoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PersonalCategoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task Export_returns_only_tasks_assigned_to_user()
    {
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var service = CreateService(
            userId,
            isAdmin: false,
            [
                CreateTask("Mine", userId, WorkCategoryId),
                CreateTask("Theirs", otherId, WorkCategoryId)
            ],
            [
                new UserProfile(userId, "Me", "me@anjaam.test", RoleNames.User),
                new UserProfile(otherId, "Other", "other@anjaam.test", RoleNames.User)
            ]);

        var csv = Encoding.UTF8.GetString((await service.ExportAsync(new ExportTasksQuery())).Content);

        Assert.Contains("Mine", csv);
        Assert.DoesNotContain("Theirs", csv);
        Assert.Contains("me@anjaam.test", csv);
    }

    [Fact]
    public async Task Export_returns_all_tasks_for_admin()
    {
        var adminId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var service = CreateService(
            adminId,
            isAdmin: true,
            [
                CreateTask("Admin task", adminId, WorkCategoryId),
                CreateTask("User task", userId, WorkCategoryId)
            ],
            [
                new UserProfile(adminId, "Admin", "admin@anjaam.test", RoleNames.Admin),
                new UserProfile(userId, "User", "user@anjaam.test", RoleNames.User)
            ]);

        var csv = Encoding.UTF8.GetString((await service.ExportAsync(new ExportTasksQuery())).Content);

        Assert.Contains("Admin task", csv);
        Assert.Contains("User task", csv);
    }

    [Fact]
    public async Task Export_applies_filters_and_is_not_page_limited()
    {
        var userId = Guid.NewGuid();
        var tasks = Enumerable.Range(1, 25)
            .Select(index => CreateTask(
                $"Alpha {index:D2}",
                userId,
                WorkCategoryId,
                status: DomainTaskStatus.Pending))
            .Concat([
                CreateTask("Beta skip", userId, WorkCategoryId, status: DomainTaskStatus.Completed)
            ])
            .ToList();

        var service = CreateService(
            userId,
            isAdmin: false,
            tasks,
            [new UserProfile(userId, "Me", "me@anjaam.test", RoleNames.User)]);

        var csv = Encoding.UTF8.GetString((await service.ExportAsync(new ExportTasksQuery(
            Search: "Alpha",
            Status: DomainTaskStatus.Pending))).Content);

        Assert.Equal(25, csv.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length - 1);
        Assert.DoesNotContain("Beta skip", csv);
    }

    [Fact]
    public async Task Export_uses_locked_header_and_labels()
    {
        var userId = Guid.NewGuid();
        var due = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        var service = CreateService(
            userId,
            isAdmin: false,
            [
                CreateTask(
                    "Launch",
                    userId,
                    WorkCategoryId,
                    description: "Ship, then celebrate",
                    status: DomainTaskStatus.InProgress,
                    priority: TaskPriority.High,
                    dueDate: due)
            ],
            [new UserProfile(userId, "Me", "me@anjaam.test", RoleNames.User)]);

        var result = await service.ExportAsync(new ExportTasksQuery());
        var csv = Encoding.UTF8.GetString(result.Content);
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(TaskCsvFormatter.Header, lines[0].TrimEnd('\r'));
        Assert.Equal(TaskCsvFormatter.ContentType, result.ContentType);
        Assert.Equal(TaskCsvFormatter.FileName, result.FileName);
        Assert.Contains("In progress", csv);
        Assert.Contains("High", csv);
        Assert.Contains("Work", csv);
        Assert.Contains("2026-05-01", csv);
        Assert.Contains("\"Ship, then celebrate\"", csv);
    }

    [Fact]
    public async Task Export_allows_empty_description_and_due_date()
    {
        var userId = Guid.NewGuid();
        var service = CreateService(
            userId,
            isAdmin: false,
            [CreateTask("Bare", userId, PersonalCategoryId, description: null, dueDate: null)],
            [new UserProfile(userId, "Me", "me@anjaam.test", RoleNames.User)],
            categories:
            [
                new CategoryReadModel(WorkCategoryId, "Work"),
                new CategoryReadModel(PersonalCategoryId, "Personal")
            ]);

        var csv = Encoding.UTF8.GetString((await service.ExportAsync(new ExportTasksQuery())).Content);
        var dataLine = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries)[1].TrimEnd('\r');

        Assert.Equal("Bare,,Pending,Medium,Personal,,me@anjaam.test", dataLine);
    }

    [Fact]
    public async Task Export_forbids_assignee_filter_for_non_admin()
    {
        var userId = Guid.NewGuid();
        var service = CreateService(
            userId,
            isAdmin: false,
            [],
            [new UserProfile(userId, "Me", "me@anjaam.test", RoleNames.User)]);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ExportAsync(new ExportTasksQuery(AssigneeId: Guid.NewGuid())));
    }

    [Fact]
    public async Task Export_throws_when_unauthenticated()
    {
        var service = CreateService(
            null,
            isAdmin: false,
            [],
            []);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.ExportAsync(new ExportTasksQuery()));
    }

    private static ExportTasksService CreateService(
        Guid? userId,
        bool isAdmin,
        IReadOnlyList<TaskItem> tasks,
        IReadOnlyList<UserProfile> profiles,
        IReadOnlyList<CategoryReadModel>? categories = null)
    {
        return new ExportTasksService(
            new FakeCurrentUser(userId, isAdmin),
            new FakeTaskRepository(tasks),
            new FakeCategories(categories ?? [new CategoryReadModel(WorkCategoryId, "Work")]),
            new FakeDirectory(profiles));
    }

    private static TaskItem CreateTask(
        string title,
        Guid assigneeId,
        Guid categoryId,
        string? description = null,
        DomainTaskStatus status = DomainTaskStatus.Pending,
        TaskPriority priority = TaskPriority.Medium,
        DateTime? dueDate = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = description,
            DueDate = dueDate,
            Status = status,
            Priority = priority,
            CategoryId = categoryId,
            AssigneeId = assigneeId,
            CreatorId = assigneeId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsActive = true
        };

    private sealed class FakeCurrentUser(Guid? userId, bool isAdmin) : ICurrentUserAccessor
    {
        public Guid? UserId => userId;

        public bool IsInRole(string role) =>
            isAdmin && string.Equals(role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FakeDirectory(IReadOnlyList<UserProfile> profiles) : IUserDirectory
    {
        public Task<UserProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(profiles.FirstOrDefault(profile => profile.Id == id));

        public Task<IReadOnlyList<AccountSummary>> ListAccountsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AccountSummary>>([]);
    }

    private sealed class FakeCategories(IReadOnlyList<CategoryReadModel> categories) : ICategoryReadService
    {
        public Task<IReadOnlyList<CategoryReadModel>> GetAllAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(categories);

        public Task<bool> ExistsAsync(Guid categoryId, CancellationToken cancellationToken = default) =>
            Task.FromResult(categories.Any(category => category.Id == categoryId));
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
