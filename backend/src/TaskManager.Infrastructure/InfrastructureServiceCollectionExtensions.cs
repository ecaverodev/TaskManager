using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.Application.Abstractions;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Repositories;
using TaskManager.Infrastructure.Security;

namespace TaskManager.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public const string ConnectionStringName = "TaskManagerDatabase";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<TaskManagerDbContext>(UseSqlServerFromConfigurationAtResolveTime);

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(jwtOptions => jwtOptions.Key.Length >= JwtOptions.MinKeyLength, $"Jwt:Key must be at least {JwtOptions.MinKeyLength} characters.")
            .Validate(jwtOptions => !string.IsNullOrWhiteSpace(jwtOptions.Issuer) && !string.IsNullOrWhiteSpace(jwtOptions.Audience), "Jwt:Issuer and Jwt:Audience are required.")
            .Validate(jwtOptions => jwtOptions.ExpiryMinutes > 0, "Jwt:ExpiryMinutes must be positive.")
            .ValidateOnStart();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<ITaskReadRepository, TaskReadRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

        return services;
    }

    private static void UseSqlServerFromConfigurationAtResolveTime(IServiceProvider serviceProvider, DbContextOptionsBuilder dbContextOptions)
    {
        var connectionString = serviceProvider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing. Copy appsettings.Development.example.json to appsettings.Development.json and set it there.");
        dbContextOptions.UseSqlServer(connectionString);
    }
}
