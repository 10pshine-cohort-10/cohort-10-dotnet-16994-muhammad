using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Categories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.UnitTests.Tasks;

public class ImportTasksServiceTests
{
    private static readonly Guid WorkCategoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PersonalCategoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task Import_creates_all_valid_rows()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository([]);
        var service = CreateService(
            userId,
            isAdmin: false,
            repository,
            profiles:
            [
                new UserProfile(userId, "Me", "me@anjaam.test", RoleNames.User)
            ],
            accounts:
            [
                new AccountSummary(userId, "Me", "me@anjaam.test", RoleNames.User)
            ]);

        var csv = """
            title,description,status,priority,category,due date,assignee email
            One,First,Pending,Low,Work,2026-05-01,me@anjaam.test
            Two,,In progress,High,Personal,,me@anjaam.test
            """;

        var result = await service.ImportAsync(ToStream(csv));

        Assert.Equal(2, result.ImportedCount);
        Assert.Equal(2, repository.Items.Count);
        Assert.Equal("One", repository.Items[0].Title);
        Assert.Equal(DomainTaskStatus.Pending, repository.Items[0].Status);
        Assert.Equal(TaskPriority.Low, repository.Items[0].Priority);
        Assert.Equal(WorkCategoryId, repository.Items[0].CategoryId);
        Assert.Equal(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc), repository.Items[0].DueDate);
        Assert.Equal("Two", repository.Items[1].Title);
        Assert.Null(repository.Items[1].Description);
        Assert.Equal(DomainTaskStatus.InProgress, repository.Items[1].Status);
        Assert.Equal(PersonalCategoryId, repository.Items[1].CategoryId);
        Assert.Null(repository.Items[1].DueDate);
    }

    [Fact]
    public async Task Import_rejects_empty_file_without_writes()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository([]);
        var service = CreateService(userId, isAdmin: false, repository);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            service.ImportAsync(ToStream("   ")));

        Assert.Contains("File", ex.Errors.Keys);
        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task Import_rejects_bad_header_without_writes()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository([]);
        var service = CreateService(userId, isAdmin: false, repository);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            service.ImportAsync(ToStream("a,b,c\n1,2,3")));

        Assert.Contains("File", ex.Errors.Keys);
        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task Import_rejects_invalid_values_without_writes()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository([]);
        var service = CreateService(
            userId,
            isAdmin: false,
            repository,
            profiles: [new UserProfile(userId, "Me", "me@anjaam.test", RoleNames.User)],
            accounts: [new AccountSummary(userId, "Me", "me@anjaam.test", RoleNames.User)]);

        var csv = $"""
            {TaskCsvFormatter.Header}
            Ok,,Pending,Low,Work,,me@anjaam.test
            Bad,,Nope,Low,Work,,me@anjaam.test
            """;

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            service.ImportAsync(ToStream(csv)));

        Assert.Contains("Row2", ex.Errors.Keys);
        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task Import_requires_status()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository([]);
        var service = CreateService(
            userId,
            isAdmin: false,
            repository,
            profiles: [new UserProfile(userId, "Me", "me@anjaam.test", RoleNames.User)],
            accounts: [new AccountSummary(userId, "Me", "me@anjaam.test", RoleNames.User)]);

        var csv = $"""
            {TaskCsvFormatter.Header}
            Missing status,, ,Low,Work,,me@anjaam.test
            """;

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            service.ImportAsync(ToStream(csv)));

        Assert.Contains(ex.Errors["Row1"], message => message.Contains("Status is required", StringComparison.Ordinal));
        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task Import_forbids_user_importing_another_email()
    {
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var repository = new FakeTaskRepository([]);
        var service = CreateService(
            userId,
            isAdmin: false,
            repository,
            profiles: [new UserProfile(userId, "Me", "me@anjaam.test", RoleNames.User)],
            accounts:
            [
                new AccountSummary(userId, "Me", "me@anjaam.test", RoleNames.User),
                new AccountSummary(otherId, "Other", "other@anjaam.test", RoleNames.User)
            ]);

        var csv = $"""
            {TaskCsvFormatter.Header}
            Taken,,Pending,Low,Work,,other@anjaam.test
            """;

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            service.ImportAsync(ToStream(csv)));

        Assert.Contains(
            ex.Errors["Row1"],
            message => message.Contains("own email", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            ex.Errors["Row1"],
            message => message.Contains("not found", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task Import_hides_unknown_assignee_from_non_admin()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository([]);
        var service = CreateService(
            userId,
            isAdmin: false,
            repository,
            profiles: [new UserProfile(userId, "Me", "me@anjaam.test", RoleNames.User)],
            accounts: [new AccountSummary(userId, "Me", "me@anjaam.test", RoleNames.User)]);

        var csv = $"""
            {TaskCsvFormatter.Header}
            Ghost,,Pending,Low,Work,,nobody@anjaam.test
            """;

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            service.ImportAsync(ToStream(csv)));

        Assert.Contains(
            ex.Errors["Row1"],
            message => message.Contains("own email", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            ex.Errors["Row1"],
            message => message.Contains("not found", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task Import_ignores_blank_trailing_rows()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository([]);
        var service = CreateService(
            userId,
            isAdmin: false,
            repository,
            profiles: [new UserProfile(userId, "Me", "me@anjaam.test", RoleNames.User)],
            accounts: [new AccountSummary(userId, "Me", "me@anjaam.test", RoleNames.User)]);

        var csv = $"""
            {TaskCsvFormatter.Header}
            One,,Pending,Low,Work,,me@anjaam.test

            """;

        var result = await service.ImportAsync(ToStream(csv));

        Assert.Equal(1, result.ImportedCount);
        Assert.Single(repository.Items);
    }

    [Fact]
    public async Task Import_allows_admin_to_assign_any_account()
    {
        var adminId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var repository = new FakeTaskRepository([]);
        var service = CreateService(
            adminId,
            isAdmin: true,
            repository,
            profiles: [new UserProfile(adminId, "Admin", "admin@anjaam.test", RoleNames.Admin)],
            accounts:
            [
                new AccountSummary(adminId, "Admin", "admin@anjaam.test", RoleNames.Admin),
                new AccountSummary(userId, "User", "user@anjaam.test", RoleNames.User)
            ]);

        var csv = $"""
            {TaskCsvFormatter.Header}
            For user,,Completed,Medium,Work,2026-06-01,user@anjaam.test
            """;

        var result = await service.ImportAsync(ToStream(csv));

        Assert.Equal(1, result.ImportedCount);
        Assert.Equal(userId, repository.Items[0].AssigneeId);
        Assert.Equal(adminId, repository.Items[0].CreatorId);
    }

    private static ImportTasksService CreateService(
        Guid? userId,
        bool isAdmin,
        FakeTaskRepository repository,
        IReadOnlyList<UserProfile>? profiles = null,
        IReadOnlyList<AccountSummary>? accounts = null)
    {
        profiles ??= [];
        accounts ??= [];

        return new ImportTasksService(
            new FakeCurrentUser(userId, isAdmin),
            new FakeCategories(
            [
                new CategoryReadModel(WorkCategoryId, "Work"),
                new CategoryReadModel(PersonalCategoryId, "Personal")
            ]),
            new FakeDirectory(profiles, accounts),
            repository,
            new FakeTaskChangePublisher(),
            NullLogger<ImportTasksService>.Instance);
    }

    private sealed class FakeTaskChangePublisher : ITaskChangePublisher
    {
        public Task PublishUpsertedAsync(TaskSummary task, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task PublishRemovedAsync(
            Guid taskId,
            Guid audienceAssigneeId,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private static MemoryStream ToStream(string csv) =>
        new(Encoding.UTF8.GetBytes(csv));

    private sealed class FakeCurrentUser(Guid? userId, bool isAdmin) : ICurrentUserAccessor
    {
        public Guid? UserId => userId;

        public bool IsInRole(string role) =>
            isAdmin && string.Equals(role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FakeDirectory(
        IReadOnlyList<UserProfile> profiles,
        IReadOnlyList<AccountSummary> accounts) : IUserDirectory
    {
        public Task<UserProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(profiles.FirstOrDefault(profile => profile.Id == id));

        public Task<IReadOnlyList<AccountSummary>> ListAccountsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(accounts);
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
        public List<TaskItem> Items { get; } = seed.ToList();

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
            CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<TaskItem>, int)>(([], 0));

        public Task<TaskStatusCounts> CountVisibleByStatusAsync(
            Guid? assigneeFilter,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new TaskStatusCounts(0, 0, 0));
    }
}
