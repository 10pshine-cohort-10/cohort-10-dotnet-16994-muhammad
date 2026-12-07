using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.Infrastructure.Persistence.Seed;
using TaskManagement.IntegrationTests.Support;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.IntegrationTests.Tasks;

[Collection("AnjaamApi")]
public class CreateTaskApiTests
{
    private readonly AnjaamWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CreateTaskApiTests(AnjaamWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Create_returns_created_for_authenticated_user_assigning_self()
    {
        var email = $"create-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");
        var userId = await GetUserIdAsync(token);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new CreateTaskRequest(
            "Write tests",
            CategorySeedData.WorkId,
            userId));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;
        Assert.Equal("Write tests", root.GetProperty("title").GetString());
        Assert.Equal((int)DomainTaskStatus.Pending, root.GetProperty("status").GetInt32());
        Assert.Equal(1, root.GetProperty("priority").GetInt32());
        Assert.Equal(userId, root.GetProperty("assigneeId").GetGuid());
        Assert.Equal(userId, root.GetProperty("creatorId").GetGuid());
        Assert.False(string.IsNullOrWhiteSpace(response.Headers.Location?.ToString()));
    }

    [Fact]
    public async Task Create_forbids_user_assigning_another_account()
    {
        var email = $"user-{Guid.NewGuid():N}@anjaam.test";
        var otherEmail = $"other-{Guid.NewGuid():N}@anjaam.test";
        await RegisterAsync(email, "Passw0rd!");
        await RegisterAsync(otherEmail, "Passw0rd!");
        var token = await LoginAsync(email, "Passw0rd!");
        var otherId = await GetUserIdAsync(await LoginAsync(otherEmail, "Passw0rd!"));

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new CreateTaskRequest(
            "Not allowed",
            CategorySeedData.PersonalId,
            otherId));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_requires_authentication()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest(
                "Anonymous",
                CategorySeedData.StudyId,
                Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_allows_admin_to_assign_another_account()
    {
        var adminEmail = $"admin-{Guid.NewGuid():N}@anjaam.test";
        var userEmail = $"assignee-{Guid.NewGuid():N}@anjaam.test";
        await CreateAdminAsync(adminEmail, "AdminPass1!");
        await RegisterAsync(userEmail, "Passw0rd!");
        var adminToken = await LoginAsync(adminEmail, "AdminPass1!");
        var userId = await GetUserIdAsync(await LoginAsync(userEmail, "Passw0rd!"));

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        request.Content = JsonContent.Create(new CreateTaskRequest(
            "Admin created",
            CategorySeedData.StudyId,
            userId,
            Status: DomainTaskStatus.Completed,
            Priority: TaskPriority.Low));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(userId, document.RootElement.GetProperty("assigneeId").GetGuid());
        Assert.Equal((int)DomainTaskStatus.Completed, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(0, document.RootElement.GetProperty("priority").GetInt32());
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

    private async Task<Guid> GetUserIdAsync(string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return document.RootElement.GetProperty("id").GetGuid();
    }
}
