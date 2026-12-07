using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Tasks;
using TaskManagement.Infrastructure.Persistence.Seed;
using TaskManagement.IntegrationTests.Support;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.IntegrationTests.Tasks;

[Collection("AnjaamApi")]
public class ListTasksApiTests
{
    private readonly HttpClient _client;

    public ListTasksApiTests(AnjaamWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task List_returns_created_task_for_authenticated_user()
    {
        var email = $"list-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");
        var userId = await GetUserIdAsync(token);

        await CreateTaskAsync(token, "Visible task", userId);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/tasks?page=1");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;
        Assert.Equal(1, root.GetProperty("page").GetInt32());
        Assert.Equal(20, root.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, root.GetProperty("totalCount").GetInt32());
        Assert.Equal("Visible task", root.GetProperty("items")[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task List_requires_authentication()
    {
        var response = await _client.GetAsync("/api/tasks");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_hides_other_users_tasks_from_regular_user()
    {
        var email = $"viewer-{Guid.NewGuid():N}@anjaam.test";
        var otherEmail = $"owner-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        await RegisterAsync(otherEmail, "Passw0rd!");

        var viewerToken = await LoginAsync(email, "Passw0rd!");
        var ownerToken = await LoginAsync(otherEmail, "Passw0rd!");
        var ownerId = await GetUserIdAsync(ownerToken);

        await CreateTaskAsync(ownerToken, "Secret task", ownerId);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/tasks");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", viewerToken);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(0, document.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, document.RootElement.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task List_filters_by_search_and_status()
    {
        var email = $"filter-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");
        var userId = await GetUserIdAsync(token);

        await CreateTaskAsync(token, "Alpha report", userId, DomainTaskStatus.Pending);
        await CreateTaskAsync(token, "Alpha review", userId, DomainTaskStatus.InProgress);
        await CreateTaskAsync(token, "Beta report", userId, DomainTaskStatus.InProgress);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tasks?search=alpha&status={(int)DomainTaskStatus.InProgress}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;
        Assert.Equal(1, root.GetProperty("totalCount").GetInt32());
        Assert.Equal("Alpha review", root.GetProperty("items")[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task List_forbids_regular_user_assignee_filter()
    {
        var email = $"nofilter-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tasks?assigneeId={Guid.NewGuid()}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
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

    private async Task CreateTaskAsync(
        string token,
        string title,
        Guid assigneeId,
        DomainTaskStatus? status = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new CreateTaskRequest(
            title,
            CategorySeedData.WorkId,
            assigneeId,
            Status: status));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
