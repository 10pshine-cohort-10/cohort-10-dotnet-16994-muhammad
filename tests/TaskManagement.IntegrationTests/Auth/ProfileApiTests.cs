using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.Auth;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.Infrastructure.Persistence.Seed;
using TaskManagement.IntegrationTests.Support;

namespace TaskManagement.IntegrationTests.Auth;

[Collection("AnjaamApi")]
public class ProfileApiTests
{
    private readonly AnjaamWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ProfileApiTests(AnjaamWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Me_returns_current_user_profile()
    {
        var email = $"me-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;
        Assert.Equal(email, root.GetProperty("email").GetString());
        Assert.Equal("Test User", root.GetProperty("displayName").GetString());
        Assert.Equal(RoleNames.User, root.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Users_list_forbidden_for_regular_user()
    {
        var email = $"user-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Users_list_returns_accounts_for_admin()
    {
        var adminEmail = $"admin-{Guid.NewGuid():N}@anjaam.test";
        await CreateAdminAsync(adminEmail, "AdminPass1!");
        var token = await LoginAsync(adminEmail, "AdminPass1!");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
        Assert.Contains(
            document.RootElement.EnumerateArray(),
            item => item.GetProperty("email").GetString() == adminEmail
                && item.GetProperty("role").GetString() == RoleNames.Admin
                && !string.IsNullOrWhiteSpace(item.GetProperty("displayName").GetString()));
    }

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
}
