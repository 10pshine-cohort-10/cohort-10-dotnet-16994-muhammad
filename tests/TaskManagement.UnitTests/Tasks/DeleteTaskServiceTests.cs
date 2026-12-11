using Microsoft.Extensions.Logging.Abstractions;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.UnitTests.Tasks;

public class DeleteTaskServiceTests
{
    private static readonly Guid CategoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task Delete_soft_deletes_own_task()
    {
        var userId = Guid.NewGuid();
        var task = CreateTask("Mine", userId);
        var repository = new FakeTaskRepository([task]);
        var publisher = new FakeTaskChangePublisher();
        var service = CreateService(userId, isAdmin: false, repository, publisher);

        await service.DeleteAsync(task.Id);

        Assert.False(task.IsActive);
        Assert.NotNull(task.DeletedAt);
        Assert.Single(repository.Items);
        Assert.True(repository.SaveChangesCalled);
        Assert.Single(publisher.Removals);
        Assert.Equal(task.Id, publisher.Removals[0].TaskId);
        Assert.Equal(userId, publisher.Removals[0].Audience);
    }

    [Fact]
    public async Task Delete_returns_not_found_for_other_users_task()
    {
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var task = CreateTask("Theirs", otherId);
        var service = CreateService(userId, isAdmin: false, new FakeTaskRepository([task]));

        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(task.Id));
        Assert.True(task.IsActive);
        Assert.Null(task.DeletedAt);
    }

    [Fact]
    public async Task Delete_returns_not_found_for_missing_id()
    {
        var userId = Guid.NewGuid();
        var service = CreateService(userId, isAdmin: false, new FakeTaskRepository([]));

        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Delete_allows_admin_to_delete_any_task()
    {
        var adminId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var task = CreateTask("User task", userId);
        var repository = new FakeTaskRepository([task]);
        var service = CreateService(adminId, isAdmin: true, repository);

        await service.DeleteAsync(task.Id);

        Assert.False(task.IsActive);
        Assert.NotNull(task.DeletedAt);
    }

    [Fact]
    public async Task Delete_throws_when_not_signed_in()
    {
        var service = CreateService(null, isAdmin: false, new FakeTaskRepository([]));

        await Assert.ThrowsAsync<UnauthorizedException>(() => service.DeleteAsync(Guid.NewGuid()));
    }

    private static DeleteTaskService CreateService(
        Guid? userId,
        bool isAdmin,
        FakeTaskRepository repository,
        FakeTaskChangePublisher? publisher = null)
    {
        var accessor = new FakeCurrentUser(userId, isAdmin);
        return new DeleteTaskService(
            accessor,
            new TaskAccessPolicy(accessor),
            repository,
            publisher ?? new FakeTaskChangePublisher(),
            NullLogger<DeleteTaskService>.Instance);
    }

    private sealed class FakeTaskChangePublisher : ITaskChangePublisher
    {
        public List<(Guid TaskId, Guid Audience)> Removals { get; } = [];

        public Task PublishUpsertedAsync(TaskSummary task, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task PublishRemovedAsync(
            Guid taskId,
            Guid audienceAssigneeId,
            CancellationToken cancellationToken = default)
        {
            Removals.Add((taskId, audienceAssigneeId));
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
        public List<TaskItem> Items { get; } = seed.ToList();

        public bool SaveChangesCalled { get; private set; }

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
            IEnumerable<TaskItem> query = Items.Where(task => task.IsActive);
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
