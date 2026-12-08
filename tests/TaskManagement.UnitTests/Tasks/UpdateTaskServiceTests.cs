using Microsoft.Extensions.Logging.Abstractions;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Categories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.UnitTests.Tasks;

public class UpdateTaskServiceTests
{
    private static readonly Guid WorkCategoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PersonalCategoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task Update_allows_user_to_edit_own_task()
    {
        var userId = Guid.NewGuid();
        var task = CreateTask("Original", userId);
        var repository = new FakeTaskRepository([task]);
        var service = CreateService(userId, isAdmin: false, repository);

        var result = await service.UpdateAsync(task.Id, new UpdateTaskRequest(
            "Updated title",
            PersonalCategoryId,
            userId,
            DomainTaskStatus.InProgress,
            TaskPriority.High,
            Description: "New notes",
            DueDate: DateTime.UtcNow.AddDays(3)));

        Assert.Equal("Updated title", result.Title);
        Assert.Equal("New notes", result.Description);
        Assert.Equal(DomainTaskStatus.InProgress, result.Status);
        Assert.Equal(TaskPriority.High, result.Priority);
        Assert.Equal(PersonalCategoryId, result.CategoryId);
        Assert.Equal(userId, result.AssigneeId);
        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task Update_forbids_user_changing_assignee()
    {
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var task = CreateTask("Mine", userId);
        var service = CreateService(
            userId,
            isAdmin: false,
            new FakeTaskRepository([task]),
            knownUsers:
            [
                new UserProfile(userId, "Self", "self@anjaam.test", RoleNames.User),
                new UserProfile(otherId, "Other", "other@anjaam.test", RoleNames.User)
            ]);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.UpdateAsync(task.Id, new UpdateTaskRequest(
                "Still mine",
                WorkCategoryId,
                otherId,
                DomainTaskStatus.Pending,
                TaskPriority.Medium)));
    }

    [Fact]
    public async Task Update_allows_admin_to_reassign()
    {
        var adminId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var newAssigneeId = Guid.NewGuid();
        var task = CreateTask("Reassign me", ownerId);
        var publisher = new FakeTaskChangePublisher();
        var service = CreateService(
            adminId,
            isAdmin: true,
            new FakeTaskRepository([task]),
            knownUsers:
            [
                new UserProfile(adminId, "Admin", "admin@anjaam.test", RoleNames.Admin),
                new UserProfile(ownerId, "Owner", "owner@anjaam.test", RoleNames.User),
                new UserProfile(newAssigneeId, "New", "new@anjaam.test", RoleNames.User)
            ],
            publisher);

        var result = await service.UpdateAsync(task.Id, new UpdateTaskRequest(
            "Reassigned",
            WorkCategoryId,
            newAssigneeId,
            DomainTaskStatus.Pending,
            TaskPriority.Medium));

        Assert.Equal(newAssigneeId, result.AssigneeId);
        Assert.Equal("Reassigned", result.Title);
        Assert.Equal(2, publisher.Events.Count);
        Assert.Equal("removed", publisher.Events[0].Kind);
        Assert.Equal(ownerId, publisher.Events[0].Audience);
        Assert.Equal("upserted", publisher.Events[1].Kind);
        Assert.Equal(newAssigneeId, publisher.Events[1].Audience);
    }

    [Fact]
    public async Task Update_publishes_only_upsert_when_assignee_unchanged()
    {
        var userId = Guid.NewGuid();
        var task = CreateTask("Mine", userId);
        var publisher = new FakeTaskChangePublisher();
        var service = CreateService(userId, isAdmin: false, new FakeTaskRepository([task]), publisher: publisher);

        await service.UpdateAsync(task.Id, new UpdateTaskRequest(
            "Still mine",
            WorkCategoryId,
            userId,
            DomainTaskStatus.InProgress,
            TaskPriority.High));

        Assert.Single(publisher.Events);
        Assert.Equal("upserted", publisher.Events[0].Kind);
        Assert.Equal(userId, publisher.Events[0].Audience);
    }

    [Fact]
    public async Task Update_returns_not_found_for_other_users_task()
    {
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var task = CreateTask("Theirs", otherId);
        var service = CreateService(userId, isAdmin: false, new FakeTaskRepository([task]));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateAsync(task.Id, new UpdateTaskRequest(
                "Nope",
                WorkCategoryId,
                userId,
                DomainTaskStatus.Pending,
                TaskPriority.Medium)));
    }

    [Fact]
    public async Task Update_returns_not_found_for_missing_id()
    {
        var userId = Guid.NewGuid();
        var service = CreateService(userId, isAdmin: false, new FakeTaskRepository([]));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateAsync(Guid.NewGuid(), new UpdateTaskRequest(
                "Missing",
                WorkCategoryId,
                userId,
                DomainTaskStatus.Pending,
                TaskPriority.Medium)));
    }

    [Fact]
    public async Task Update_past_due_date_does_not_change_status()
    {
        var userId = Guid.NewGuid();
        var task = CreateTask("Keep pending", userId);
        task.Status = DomainTaskStatus.Pending;
        var service = CreateService(userId, isAdmin: false, new FakeTaskRepository([task]));

        var result = await service.UpdateAsync(task.Id, new UpdateTaskRequest(
            "Keep pending",
            WorkCategoryId,
            userId,
            DomainTaskStatus.Pending,
            TaskPriority.Medium,
            DueDate: DateTime.UtcNow.AddDays(-2)));

        Assert.Equal(DomainTaskStatus.Pending, result.Status);
        Assert.NotNull(result.DueDate);
        Assert.True(result.DueDate < DateTime.UtcNow);
    }

    [Fact]
    public async Task Update_throws_when_not_signed_in()
    {
        var service = CreateService(
            userId: null,
            isAdmin: false,
            new FakeTaskRepository([]));

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.UpdateAsync(Guid.NewGuid(), new UpdateTaskRequest(
                "Anon",
                WorkCategoryId,
                Guid.NewGuid(),
                DomainTaskStatus.Pending,
                TaskPriority.Medium)));
    }

    private static UpdateTaskService CreateService(
        Guid? userId,
        bool isAdmin,
        FakeTaskRepository repository,
        IReadOnlyList<UserProfile>? knownUsers = null,
        FakeTaskChangePublisher? publisher = null)
    {
        knownUsers ??= userId is { } id
            ?
            [
                new UserProfile(id, "Caller", "caller@anjaam.test", isAdmin ? RoleNames.Admin : RoleNames.User)
            ]
            : [];

        var accessor = new FakeCurrentUser(userId, isAdmin);
        return new UpdateTaskService(
            accessor,
            new TaskAccessPolicy(accessor),
            new FakeDirectory(knownUsers),
            new FakeCategories([WorkCategoryId, PersonalCategoryId]),
            repository,
            publisher ?? new FakeTaskChangePublisher(),
            NullLogger<UpdateTaskService>.Instance);
    }

    private sealed class FakeTaskChangePublisher : ITaskChangePublisher
    {
        public List<(string Kind, Guid TaskId, Guid? Audience, TaskSummary? Task)> Events { get; } = [];

        public Task PublishUpsertedAsync(TaskSummary task, CancellationToken cancellationToken = default)
        {
            Events.Add(("upserted", task.Id, task.AssigneeId, task));
            return Task.CompletedTask;
        }

        public Task PublishRemovedAsync(
            Guid taskId,
            Guid audienceAssigneeId,
            CancellationToken cancellationToken = default)
        {
            Events.Add(("removed", taskId, audienceAssigneeId, null));
            return Task.CompletedTask;
        }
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
            CategoryId = WorkCategoryId,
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

    private sealed class FakeTaskRepository(IReadOnlyList<TaskItem> seed) : ITaskRepository
    {
        private readonly List<TaskItem> _items = seed.ToList();

        public bool SaveChangesCalled { get; private set; }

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

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCalled = true;
            return Task.CompletedTask;
        }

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
