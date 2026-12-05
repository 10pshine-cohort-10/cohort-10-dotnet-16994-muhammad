using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskManagement.Application.Auth;
using TaskManagement.IntegrationTests.Support;

namespace TaskManagement.IntegrationTests.Auth;

public class RegisterApiTests : IClassFixture<AnjaamWebApplicationFactory>
{
    private readonly HttpClient _client;

    public RegisterApiTests(AnjaamWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_returns_201_without_token()
    {
        var email = $"user-{Guid.NewGuid():N}@anjaam.test";
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterUserRequest("Ada Lovelace", email, "Passw0rd!"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;

        Assert.True(root.TryGetProperty("id", out _));
        Assert.Equal(email, root.GetProperty("email").GetString());
        Assert.Equal("Ada Lovelace", root.GetProperty("displayName").GetString());
        Assert.False(root.TryGetProperty("token", out _));
        Assert.False(root.TryGetProperty("accessToken", out _));
    }

    [Fact]
    public async Task Register_duplicate_email_returns_400()
    {
        var email = $"dup-{Guid.NewGuid():N}@anjaam.test";
        var request = new RegisterUserRequest("First User", email, "Passw0rd!");

        var first = await _client.PostAsJsonAsync("/api/auth/register", request);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await _client.PostAsJsonAsync("/api/auth/register", request);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Register_weak_password_returns_400()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterUserRequest("Weak User", $"weak-{Guid.NewGuid():N}@anjaam.test", "password"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
