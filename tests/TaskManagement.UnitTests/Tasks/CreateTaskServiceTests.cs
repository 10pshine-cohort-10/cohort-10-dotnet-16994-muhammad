using Microsoft.Extensions.Logging.Abstractions;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Categories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.UnitTests.Tasks;

public class CreateTaskServiceTests
{
    private static readonly Guid WorkCategoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task Create_defaults_status_pending_and_priority_medium()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository();
        var publisher = new FakeTaskChangePublisher();
        var service = CreateService(userId, isAdmin: false, repository, publisher: publisher);

        var result = await service.CreateAsync(new CreateTaskRequest(
            "Ship MVP",
            WorkCategoryId,
            userId));

        Assert.Equal(DomainTaskStatus.Pending, result.Status);
        Assert.Equal(TaskPriority.Medium, result.Priority);
        Assert.Equal(userId, result.CreatorId);
        Assert.Equal(userId, result.AssigneeId);
        Assert.Single(repository.Items);
        Assert.Single(publisher.Upserts);
        Assert.Equal(result.Id, publisher.Upserts[0].Id);
    }

    [Fact]
    public async Task Create_accepts_explicit_status_and_priority()
    {
        var userId = Guid.NewGuid();
        var service = CreateService(userId, isAdmin: false, new FakeTaskRepository());

        var result = await service.CreateAsync(new CreateTaskRequest(
            "Review PR",
            WorkCategoryId,
            userId,
            Status: DomainTaskStatus.InProgress,
            Priority: TaskPriority.High));

        Assert.Equal(DomainTaskStatus.InProgress, result.Status);
        Assert.Equal(TaskPriority.High, result.Priority);
    }

    [Fact]
    public async Task Create_rejects_user_assigning_someone_else()
    {
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var service = CreateService(
            userId,
            isAdmin: false,
            new FakeTaskRepository(),
            knownUsers:
            [
                new UserProfile(userId, "Self", "self@anjaam.test", RoleNames.User),
                new UserProfile(otherId, "Other", "other@anjaam.test", RoleNames.User)
            ]);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.CreateAsync(new CreateTaskRequest("Blocked", WorkCategoryId, otherId)));
    }

    [Fact]
    public async Task Create_rejects_unknown_assignee_as_forbidden_for_non_admin()
    {
        var userId = Guid.NewGuid();
        var unknownId = Guid.NewGuid();
        var service = CreateService(
            userId,
            isAdmin: false,
            new FakeTaskRepository(),
            knownUsers: [new UserProfile(userId, "Self", "self@anjaam.test", RoleNames.User)]);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.CreateAsync(new CreateTaskRequest("Ghost", WorkCategoryId, unknownId)));
    }

    [Fact]
    public async Task Create_allows_admin_to_assign_another_account()
    {
        var adminId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var service = CreateService(
            adminId,
            isAdmin: true,
            new FakeTaskRepository(),
            knownUsers:
            [
                new UserProfile(adminId, "Admin", "admin@anjaam.test", RoleNames.Admin),
                new UserProfile(assigneeId, "User", "user@anjaam.test", RoleNames.User)
            ]);

        var result = await service.CreateAsync(new CreateTaskRequest(
            "Admin assign",
            WorkCategoryId,
            assigneeId));

        Assert.Equal(assigneeId, result.AssigneeId);
        Assert.Equal(adminId, result.CreatorId);
    }

    [Fact]
    public async Task Create_rejects_missing_title_category_and_assignee()
    {
        var userId = Guid.NewGuid();
        var service = CreateService(userId, isAdmin: false, new FakeTaskRepository());

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(new CreateTaskRequest("  ", Guid.Empty, Guid.Empty)));

        Assert.True(exception.Errors.ContainsKey("Title"));
        Assert.True(exception.Errors.ContainsKey("CategoryId"));
        Assert.True(exception.Errors.ContainsKey("AssigneeId"));
    }

    [Fact]
    public async Task Create_rejects_unknown_category()
    {
        var userId = Guid.NewGuid();
        var service = CreateService(userId, isAdmin: false, new FakeTaskRepository());

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(new CreateTaskRequest(
                "No category",
                Guid.NewGuid(),
                userId)));

        Assert.True(exception.Errors.ContainsKey("CategoryId"));
    }

    private static CreateTaskService CreateService(
        Guid userId,
        bool isAdmin,
        FakeTaskRepository repository,
        IReadOnlyList<UserProfile>? knownUsers = null,
        FakeTaskChangePublisher? publisher = null)
    {
        knownUsers ??=
        [
            new UserProfile(userId, "Caller", "caller@anjaam.test", isAdmin ? RoleNames.Admin : RoleNames.User)
        ];

        var accessor = new FakeCurrentUser(userId, isAdmin);
        return new CreateTaskService(
            accessor,
            new TaskAccessPolicy(accessor),
            new FakeDirectory(knownUsers),
            new FakeCategories([WorkCategoryId]),
            repository,
            publisher ?? new FakeTaskChangePublisher(),
            NullLogger<CreateTaskService>.Instance);
    }

    private sealed class FakeTaskChangePublisher : ITaskChangePublisher
    {
        public List<TaskSummary> Upserts { get; } = [];

        public Task PublishUpsertedAsync(TaskSummary task, CancellationToken cancellationToken = default)
        {
            Upserts.Add(task);
            return Task.CompletedTask;
        }

        public Task PublishRemovedAsync(
            Guid taskId,
            Guid audienceAssigneeId,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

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

    private sealed class FakeCategories(IReadOnlyList<Guid> ids) : ICategoryReadService
    {
        public Task<IReadOnlyList<CategoryReadModel>> GetAllAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CategoryReadModel>>(
                ids.Select(id => new CategoryReadModel(id, "Work")).ToList());

        public Task<bool> ExistsAsync(Guid categoryId, CancellationToken cancellationToken = default) =>
            Task.FromResult(ids.Contains(categoryId));
    }

    private sealed class FakeTaskRepository : ITaskRepository
    {
        public List<TaskItem> Items { get; } = [];

        public Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
        {
            Items.Add(task);
            return Task.CompletedTask;
        }

        public Task AddRangeAsync(
            IReadOnlyList<TaskItem> tasks,
            CancellationToken cancellationToken = default)
        {
            Items.AddRange(tasks);
            return Task.CompletedTask;
        }

        public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(task => task.Id == id && task.IsActive));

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
            IEnumerable<TaskItem> query = Items;
            if (visibilityAssigneeId is { } assigneeId)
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
            IEnumerable<TaskItem> query = Items.Where(task => task.IsActive);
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
