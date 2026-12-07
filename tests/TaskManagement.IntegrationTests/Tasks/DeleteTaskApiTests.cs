using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Tasks;
using TaskManagement.Infrastructure.Persistence.Seed;
using TaskManagement.IntegrationTests.Support;

namespace TaskManagement.IntegrationTests.Tasks;

[Collection("AnjaamApi")]
public class DeleteTaskApiTests
{
    private readonly HttpClient _client;

    public DeleteTaskApiTests(AnjaamWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Delete_returns_no_content_and_hides_task()
    {
        var email = $"delete-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");
        var userId = await GetUserIdAsync(token);
        var taskId = await CreateTaskAsync(token, "Remove me", userId);

        using var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, $"/api/tasks/{taskId}");
        deleteRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var deleteResponse = await _client.SendAsync(deleteRequest);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/tasks/{taskId}");
        getRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var getResponse = await _client.SendAsync(getRequest);
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_returns_not_found_for_other_users_task()
    {
        var email = $"deleter-{Guid.NewGuid():N}@anjaam.test";
        var otherEmail = $"owner-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        await RegisterAsync(otherEmail, "Passw0rd!");

        var deleterToken = await LoginAsync(email, "Passw0rd!");
        var ownerToken = await LoginAsync(otherEmail, "Passw0rd!");
        var ownerId = await GetUserIdAsync(ownerToken);
        var taskId = await CreateTaskAsync(ownerToken, "Not yours", ownerId);

        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/tasks/{taskId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", deleterToken);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_requires_authentication()
    {
        var response = await _client.DeleteAsync($"/api/tasks/{Guid.NewGuid()}");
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
