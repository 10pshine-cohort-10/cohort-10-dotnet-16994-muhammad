using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Tasks;
using TaskManagement.IntegrationTests.Support;

namespace TaskManagement.IntegrationTests.Tasks;

[Collection("AnjaamApi")]
public class ImportTasksApiTests
{
    private readonly HttpClient _client;

    public ImportTasksApiTests(AnjaamWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Import_returns_imported_count_for_valid_csv()
    {
        var email = $"import-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");

        var csv = $"""
            {TaskCsvFormatter.Header}
            Import me,From API,Pending,Medium,Work,2026-07-01,{email}
            """;

        using var request = CreateImportRequest(token, csv);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(1, document.RootElement.GetProperty("importedCount").GetInt32());

        using var listRequest = new HttpRequestMessage(HttpMethod.Get, "/api/tasks");
        listRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var listResponse = await _client.SendAsync(listRequest);
        listResponse.EnsureSuccessStatusCode();

        using var listDocument = await JsonDocument.ParseAsync(await listResponse.Content.ReadAsStreamAsync());
        Assert.Equal(1, listDocument.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal("Import me", listDocument.RootElement.GetProperty("items")[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task Import_requires_authentication()
    {
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent("x"u8.ToArray()), "file", "tasks.csv");

        var response = await _client.PostAsync("/api/tasks/import", content);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Import_invalid_csv_returns_row_errors_and_writes_nothing()
    {
        var email = $"import-bad-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");

        var csv = $"""
            {TaskCsvFormatter.Header}
            Good,,Pending,Low,Work,,{email}
            Bad,,NotAStatus,Low,Work,,{email}
            """;

        using var request = CreateImportRequest(token, csv);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Row2", out _));

        using var listRequest = new HttpRequestMessage(HttpMethod.Get, "/api/tasks");
        listRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var listResponse = await _client.SendAsync(listRequest);
        listResponse.EnsureSuccessStatusCode();

        using var listDocument = await JsonDocument.ParseAsync(await listResponse.Content.ReadAsStreamAsync());
        Assert.Equal(0, listDocument.RootElement.GetProperty("totalCount").GetInt32());
    }

    private static HttpRequestMessage CreateImportRequest(string token, string csv)
    {
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(csv));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        content.Add(fileContent, "file", "tasks.csv");

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks/import")
        {
            Content = content
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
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
}
