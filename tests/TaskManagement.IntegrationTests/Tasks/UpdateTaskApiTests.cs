using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Persistence.Seed;
using TaskManagement.IntegrationTests.Support;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.IntegrationTests.Tasks;

[Collection("AnjaamApi")]
public class UpdateTaskApiTests
{
    private readonly HttpClient _client;

    public UpdateTaskApiTests(AnjaamWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Update_returns_ok_for_own_task()
    {
        var email = $"update-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");
        var userId = await GetUserIdAsync(token);
        var taskId = await CreateTaskAsync(token, "Before", userId);

        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tasks/{taskId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new UpdateTaskRequest(
            "After",
            CategorySeedData.PersonalId,
            userId,
            DomainTaskStatus.InProgress,
            TaskPriority.High,
            Description: "Updated notes"));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;
        Assert.Equal(taskId, root.GetProperty("id").GetGuid());
        Assert.Equal("After", root.GetProperty("title").GetString());
        Assert.Equal((int)DomainTaskStatus.InProgress, root.GetProperty("status").GetInt32());
        Assert.Equal((int)TaskPriority.High, root.GetProperty("priority").GetInt32());
        Assert.Equal(userId, root.GetProperty("assigneeId").GetGuid());
    }

    [Fact]
    public async Task Update_returns_not_found_for_other_users_task()
    {
        var email = $"editor-{Guid.NewGuid():N}@anjaam.test";
        var otherEmail = $"owner-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        await RegisterAsync(otherEmail, "Passw0rd!");

        var editorToken = await LoginAsync(email, "Passw0rd!");
        var ownerToken = await LoginAsync(otherEmail, "Passw0rd!");
        var ownerId = await GetUserIdAsync(ownerToken);
        var editorId = await GetUserIdAsync(editorToken);
        var taskId = await CreateTaskAsync(ownerToken, "Hidden", ownerId);

        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tasks/{taskId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", editorToken);
        request.Content = JsonContent.Create(new UpdateTaskRequest(
            "Steal",
            CategorySeedData.WorkId,
            editorId,
            DomainTaskStatus.Pending,
            TaskPriority.Medium));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_forbids_user_changing_assignee()
    {
        var email = $"user-{Guid.NewGuid():N}@anjaam.test";
        var otherEmail = $"other-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        await RegisterAsync(otherEmail, "Passw0rd!");

        var token = await LoginAsync(email, "Passw0rd!");
        var userId = await GetUserIdAsync(token);
        var otherId = await GetUserIdAsync(await LoginAsync(otherEmail, "Passw0rd!"));
        var taskId = await CreateTaskAsync(token, "Stay assigned", userId);

        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tasks/{taskId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new UpdateTaskRequest(
            "Stay assigned",
            CategorySeedData.WorkId,
            otherId,
            DomainTaskStatus.Pending,
            TaskPriority.Medium));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Update_requires_authentication()
    {
        var response = await _client.PutAsJsonAsync(
            $"/api/tasks/{Guid.NewGuid()}",
            new UpdateTaskRequest(
                "Anonymous",
                CategorySeedData.StudyId,
                Guid.NewGuid(),
                DomainTaskStatus.Pending,
                TaskPriority.Medium));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task RegisterAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterUserRequest("Test User", email, password));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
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
}
