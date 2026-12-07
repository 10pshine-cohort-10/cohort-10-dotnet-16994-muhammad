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
public class CountTasksApiTests
{
    private readonly HttpClient _client;

    public CountTasksApiTests(AnjaamWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Counts_returns_status_totals_for_own_tasks()
    {
        var email = $"counts-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");
        var userId = await GetUserIdAsync(token);

        await CreateTaskAsync(token, "Pending one", userId, DomainTaskStatus.Pending);
        await CreateTaskAsync(token, "Pending two", userId, DomainTaskStatus.Pending);
        await CreateTaskAsync(token, "In progress", userId, DomainTaskStatus.InProgress);
        await CreateTaskAsync(token, "Done", userId, DomainTaskStatus.Completed);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/tasks/counts");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;
        Assert.Equal(2, root.GetProperty("pending").GetInt32());
        Assert.Equal(1, root.GetProperty("inProgress").GetInt32());
        Assert.Equal(1, root.GetProperty("completed").GetInt32());
    }

    [Fact]
    public async Task Counts_requires_authentication()
    {
        var response = await _client.GetAsync("/api/tasks/counts");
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

    private async Task CreateTaskAsync(
        string token,
        string title,
        Guid assigneeId,
        DomainTaskStatus status)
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
