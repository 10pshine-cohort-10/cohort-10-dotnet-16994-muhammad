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
public class ExportTasksApiTests
{
    private readonly HttpClient _client;

    public ExportTasksApiTests(AnjaamWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Export_returns_csv_for_authenticated_user()
    {
        var email = $"export-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");
        var userId = await GetUserIdAsync(token);

        await CreateTaskAsync(token, "Export me", userId);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/tasks/export");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);

        var disposition = response.Content.Headers.ContentDisposition;
        Assert.Equal("attachment", disposition?.DispositionType);
        Assert.Equal("anjaam-tasks.csv", disposition?.FileName);

        var csv = await response.Content.ReadAsStringAsync();
        Assert.StartsWith(TaskCsvFormatter.Header, csv.TrimStart('\uFEFF'));
        Assert.Contains("Export me", csv);
        Assert.Contains(email, csv);
        Assert.Contains("Work", csv);
    }

    [Fact]
    public async Task Export_requires_authentication()
    {
        var response = await _client.GetAsync("/api/tasks/export");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Export_forbids_regular_user_assignee_filter()
    {
        var email = $"export-forbid-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tasks/export?assigneeId={Guid.NewGuid()}");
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

    private async Task CreateTaskAsync(string token, string title, Guid assigneeId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new CreateTaskRequest(
            title,
            CategorySeedData.WorkId,
            assigneeId));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
