using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using TaskManagement.Application.Auth;
using TaskManagement.IntegrationTests.Support;

namespace TaskManagement.IntegrationTests.Auth;

public class LoginApiTests : IClassFixture<AnjaamWebApplicationFactory>
{
    private readonly HttpClient _client;

    public LoginApiTests(AnjaamWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Login_returns_access_token()
    {
        var email = $"login-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest(email, "Passw0rd!"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;

        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("accessToken").GetString()));
        Assert.Equal(3600, root.GetProperty("expiresInSeconds").GetInt32());
        Assert.False(root.TryGetProperty("password", out _));
    }

    [Fact]
    public async Task Login_wrong_password_returns_401()
    {
        var email = $"bad-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest(email, "WrongPass1!"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Verify_without_token_returns_401()
    {
        var response = await _client.GetAsync("/api/auth/verify");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Verify_with_valid_token_returns_204()
    {
        var email = $"ok-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/verify");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Verify_with_expired_token_returns_401()
    {
        var expiredToken = CreateExpiredToken();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/verify");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", expiredToken);

        var response = await _client.SendAsync(request);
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

    private static string CreateExpiredToken()
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(AnjaamWebApplicationFactory.TestJwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: "Anjaam",
            audience: "Anjaam",
            claims: [new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString())],
            notBefore: DateTime.UtcNow.AddHours(-2),
            expires: DateTime.UtcNow.AddHours(-1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
