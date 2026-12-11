using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Api.Realtime;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.Infrastructure.Persistence.Seed;
using TaskManagement.IntegrationTests.Support;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.IntegrationTests.Tasks;

[Collection("AnjaamApi")]
public class TaskRealtimeApiTests
{
    private readonly AnjaamWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public TaskRealtimeApiTests(AnjaamWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Create_notifies_assignee_and_admin_but_not_other_user()
    {
        var userAEmail = $"rt-a-{Guid.NewGuid():N}@anjaam.test";
        var userBEmail = $"rt-b-{Guid.NewGuid():N}@anjaam.test";
        var adminEmail = $"rt-admin-{Guid.NewGuid():N}@anjaam.test";

        await RegisterAsync(userAEmail, "Passw0rd!");
        await RegisterAsync(userBEmail, "Passw0rd!");
        await CreateAdminAsync(adminEmail, "AdminPass1!");

        var tokenA = await LoginAsync(userAEmail, "Passw0rd!");
        var tokenB = await LoginAsync(userBEmail, "Passw0rd!");
        var adminToken = await LoginAsync(adminEmail, "AdminPass1!");
        var userAId = await GetUserIdAsync(tokenA);

        await using var connectionA = CreateHubConnection(tokenA);
        await using var connectionB = CreateHubConnection(tokenB);
        await using var connectionAdmin = CreateHubConnection(adminToken);

        var receivedA = CreateEventWaiter(connectionA);
        var receivedB = CreateEventWaiter(connectionB);
        var receivedAdmin = CreateEventWaiter(connectionAdmin);

        await connectionA.StartAsync();
        await connectionB.StartAsync();
        await connectionAdmin.StartAsync();

        Assert.Equal(HubConnectionState.Connected, connectionA.State);
        Assert.Equal(HubConnectionState.Connected, connectionB.State);
        Assert.Equal(HubConnectionState.Connected, connectionAdmin.State);

        var taskId = await CreateTaskAsync(tokenA, "Live create", userAId);

        var eventA = await WaitForEventAsync(receivedA, TimeSpan.FromSeconds(5));
        var eventAdmin = await WaitForEventAsync(receivedAdmin, TimeSpan.FromSeconds(5));
        var eventB = await WaitForOptionalEventAsync(receivedB, TimeSpan.FromMilliseconds(500));

        Assert.Equal(TaskChangeTypes.Upserted, eventA.ChangeType);
        Assert.Equal(taskId, eventA.TaskId);
        Assert.NotNull(eventA.Task);
        Assert.Equal(userAId, eventA.Task!.AssigneeId);

        Assert.Equal(TaskChangeTypes.Upserted, eventAdmin.ChangeType);
        Assert.Equal(taskId, eventAdmin.TaskId);

        Assert.Null(eventB);
    }

    [Fact]
    public async Task Reassign_notifies_previous_assignee_removed_and_new_assignee_upserted()
    {
        var userAEmail = $"rt-ra-{Guid.NewGuid():N}@anjaam.test";
        var userBEmail = $"rt-rb-{Guid.NewGuid():N}@anjaam.test";
        var adminEmail = $"rt-radmin-{Guid.NewGuid():N}@anjaam.test";

        await RegisterAsync(userAEmail, "Passw0rd!");
        await RegisterAsync(userBEmail, "Passw0rd!");
        await CreateAdminAsync(adminEmail, "AdminPass1!");

        var tokenA = await LoginAsync(userAEmail, "Passw0rd!");
        var tokenB = await LoginAsync(userBEmail, "Passw0rd!");
        var adminToken = await LoginAsync(adminEmail, "AdminPass1!");
        var userAId = await GetUserIdAsync(tokenA);
        var userBId = await GetUserIdAsync(tokenB);

        var taskId = await CreateTaskAsync(tokenA, "Reassign live", userAId);

        await using var connectionA = CreateHubConnection(tokenA);
        await using var connectionB = CreateHubConnection(tokenB);

        var receivedA = CreateEventWaiter(connectionA);
        var receivedB = CreateEventWaiter(connectionB);

        await connectionA.StartAsync();
        await connectionB.StartAsync();

        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tasks/{taskId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        request.Content = JsonContent.Create(new UpdateTaskRequest(
            "Reassign live",
            CategorySeedData.WorkId,
            userBId,
            DomainTaskStatus.Pending,
            TaskPriority.Medium));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var eventA = await WaitForEventAsync(receivedA, TimeSpan.FromSeconds(5));
        var eventB = await WaitForEventAsync(receivedB, TimeSpan.FromSeconds(5));

        Assert.Equal(TaskChangeTypes.Removed, eventA.ChangeType);
        Assert.Equal(taskId, eventA.TaskId);
        Assert.Null(eventA.Task);

        Assert.Equal(TaskChangeTypes.Upserted, eventB.ChangeType);
        Assert.Equal(taskId, eventB.TaskId);
        Assert.NotNull(eventB.Task);
        Assert.Equal(userBId, eventB.Task!.AssigneeId);
    }

    private HubConnection CreateHubConnection(string accessToken)
    {
        return new HubConnectionBuilder()
            .WithUrl(
                new Uri(_factory.Server.BaseAddress!, "hubs/tasks"),
                options =>
                {
                    options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
                    options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken);
                    options.Transports = HttpTransportType.LongPolling;
                })
            .Build();
    }

    private static QueueWaiter CreateEventWaiter(HubConnection connection)
    {
        var waiter = new QueueWaiter();
        connection.On<RealtimeTaskChangedDto>(
            SignalRTaskChangePublisher.ClientMethodName,
            payload => waiter.Enqueue(ToEvent(payload)));
        return waiter;
    }

    private static TaskChangedEvent ToEvent(RealtimeTaskChangedDto payload)
    {
        TaskSummary? task = null;
        if (payload.Task is { } dto)
        {
            task = new TaskSummary(
                dto.Id,
                dto.Title,
                dto.Description,
                dto.DueDate,
                dto.Status,
                dto.Priority,
                dto.CategoryId,
                dto.AssigneeId,
                dto.CreatorId,
                dto.CreatedAt,
                dto.UpdatedAt);
        }

        return new TaskChangedEvent(payload.ChangeType, payload.TaskId, task);
    }

    private static async Task<TaskChangedEvent> WaitForEventAsync(
        QueueWaiter waiter,
        TimeSpan timeout)
    {
        var result = await waiter.DequeueAsync(timeout);
        Assert.True(result is not null, $"Timed out waiting for hub event after {timeout}.");
        return result!;
    }

    private static Task<TaskChangedEvent?> WaitForOptionalEventAsync(
        QueueWaiter waiter,
        TimeSpan timeout) =>
        waiter.DequeueAsync(timeout);

    private async Task RegisterAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterUserRequest("Test User", email, password));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private async Task CreateAdminAsync(string email, string password)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = "Test Admin"
        };

        var create = await userManager.CreateAsync(user, password);
        Assert.True(create.Succeeded, string.Join("; ", create.Errors.Select(error => error.Description)));

        var role = await userManager.AddToRoleAsync(user, DbSeeder.AdminRoleName);
        Assert.True(role.Succeeded, string.Join("; ", role.Errors.Select(error => error.Description)));
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest(email, password));
        response.EnsureSuccessStatusCode();

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return document.RootElement.GetProperty("accessToken").GetString()
            ?? throw new InvalidOperationException("Missing accessToken.");
    }

    private async Task<Guid> GetUserIdAsync(string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return document.RootElement.GetProperty("id").GetGuid();
    }

    private async Task<Guid> CreateTaskAsync(string token, string title, Guid assigneeId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new CreateTaskRequest(
            title,
            CategorySeedData.WorkId,
            assigneeId));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return document.RootElement.GetProperty("id").GetGuid();
    }

    private sealed class QueueWaiter
    {
        private readonly Queue<TaskChangedEvent> _events = new();
        private readonly object _gate = new();
        private TaskCompletionSource<TaskChangedEvent>? _pending;

        public void Enqueue(TaskChangedEvent evt)
        {
            lock (_gate)
            {
                if (_pending is { } waiter)
                {
                    _pending = null;
                    waiter.TrySetResult(evt);
                    return;
                }

                _events.Enqueue(evt);
            }
        }

        public async Task<TaskChangedEvent?> DequeueAsync(TimeSpan timeout)
        {
            TaskCompletionSource<TaskChangedEvent> pending;
            lock (_gate)
            {
                if (_events.Count > 0)
                {
                    return _events.Dequeue();
                }

                pending = new TaskCompletionSource<TaskChangedEvent>(
                    TaskCreationOptions.RunContinuationsAsynchronously);
                _pending = pending;
            }

            var completed = await Task.WhenAny(pending.Task, Task.Delay(timeout));
            if (completed != pending.Task)
            {
                lock (_gate)
                {
                    if (ReferenceEquals(_pending, pending))
                    {
                        _pending = null;
                    }
                }

                return null;
            }

            return await pending.Task;
        }
    }

    private sealed record RealtimeTaskChangedDto(
        string ChangeType,
        Guid TaskId,
        RealtimeTaskSummaryDto? Task);

    private sealed record RealtimeTaskSummaryDto(
        Guid Id,
        string Title,
        string? Description,
        DateTime? DueDate,
        DomainTaskStatus Status,
        TaskPriority Priority,
        Guid CategoryId,
        Guid AssigneeId,
        Guid CreatorId,
        DateTime CreatedAt,
        DateTime UpdatedAt);
}
