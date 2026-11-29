using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Persistence;
using TaskManager.TestSupport;

namespace TaskManager.Infrastructure.Tests;

public sealed class InfrastructureTestDatabase : IDisposable
{
    private const string DatabaseNameSuffix = "InfrastructureTests";

    private readonly SqlServerTestDatabase _sqlServerDatabase = new(DatabaseNameSuffix);

    public static readonly DateTime Now   = new(2026, 11, 26, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    public InfrastructureTestDatabase()
    {
        using var schemaContext = CreateFreshDbContext();
        schemaContext.Database.Migrate();
    }

    public TaskManagerDbContext CreateFreshDbContext() => _sqlServerDatabase.CreateFreshDbContext();

    public InfrastructureTestDatabase Emptied()
    {
        using var dbContext = CreateFreshDbContext();
        dbContext.Tasks.IgnoreQueryFilters().ExecuteDelete();
        dbContext.Users.IgnoreQueryFilters().ExecuteDelete();
        return this;
    }

    public async Task<User> AddUserAsync(string email = "john@example.com")
    {
        var user = User.Create(email, "John", Now);
        user.SetPasswordHash("hash");
        await using var dbContext = CreateFreshDbContext();
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();
        return user;
    }

    public void Dispose() => _sqlServerDatabase.Dispose();
}
