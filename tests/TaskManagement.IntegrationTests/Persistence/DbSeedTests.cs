using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.Infrastructure.Persistence.Seed;

namespace TaskManagement.IntegrationTests.Persistence;

public class DbSeedTests
{
    [Fact]
    public async Task Seed_creates_categories_and_local_admin()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using var provider = BuildServiceProvider(connection);
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;

        var dbContext = services.GetRequiredService<AppDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        await DbSeeder.SeedAsync(
            dbContext,
            userManager,
            roleManager,
            configuration,
            NullLogger.Instance);

        var categoryNames = await dbContext.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => category.Name)
            .ToListAsync();

        Assert.Equal(["Personal", "Study", "Work"], categoryNames);

        var admin = await userManager.FindByEmailAsync("admin@anjaam.test");
        Assert.NotNull(admin);
        Assert.Equal("Local Admin", admin.DisplayName);
        Assert.True(await userManager.IsInRoleAsync(admin, DbSeeder.AdminRoleName));
    }

    private static ServiceProvider BuildServiceProvider(SqliteConnection connection)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seed:AdminEmail"] = "admin@anjaam.test",
                ["Seed:AdminDisplayName"] = "Local Admin",
                ["Seed:AdminPassword"] = "AdminPass1!"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));

        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        return services.BuildServiceProvider();
    }
}
