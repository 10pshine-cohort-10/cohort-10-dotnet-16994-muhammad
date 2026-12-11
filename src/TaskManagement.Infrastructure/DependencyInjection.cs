using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Categories;
using TaskManagement.Application.Tasks;
using TaskManagement.Infrastructure.Auth;
using TaskManagement.Infrastructure.Categories;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.Infrastructure.Tasks;

namespace TaskManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.User.RequireUniqueEmail = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddScoped<ICategoryReadService, CategoryReadService>();
        services.AddScoped<IUserAccountWriter, IdentityUserAccountWriter>();
        services.AddScoped<IRegisterUserService, RegisterUserService>();
        services.AddScoped<IUserAuthenticator, IdentityUserAuthenticator>();
        services.AddScoped<ITokenIssuer, JwtTokenIssuer>();
        services.AddScoped<ILoginUserService, LoginUserService>();
        services.AddScoped<IUserDirectory, IdentityUserDirectory>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IAccountListService, AccountListService>();
        services.AddScoped<ITaskAccessPolicy, TaskAccessPolicy>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<ICreateTaskService, CreateTaskService>();
        services.AddScoped<IListTasksService, ListTasksService>();
        services.AddScoped<IGetTaskService, GetTaskService>();
        services.AddScoped<IUpdateTaskService, UpdateTaskService>();
        services.AddScoped<IDeleteTaskService, DeleteTaskService>();
        services.AddScoped<ICountTasksService, CountTasksService>();
        services.AddScoped<IExportTasksService, ExportTasksService>();
        services.AddScoped<IImportTasksService, ImportTasksService>();

        return services;
    }
}
