using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Abstractions;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public const string DemoUserEmail       = "demo@taskmanager.dev";
    public const string SecondDemoUserEmail = "jane@taskmanager.dev";
    public const string DemoUsersPassword   = "Demo123!";

    public static async Task InitializeAsync(
        TaskManagerDbContext dbContext,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider,
        bool seedDemoData,
        CancellationToken cancellationToken = default)
    {
        await CreateOrUpgradeSchemaAsync(dbContext, cancellationToken);
        if (!seedDemoData || await DatabaseAlreadyHasUsersAsync(dbContext, cancellationToken))
            return;

        await InsertDemoDataAsync(dbContext, passwordHasher, timeProvider, cancellationToken);
    }

    public static async Task ResetDemoDataAsync(
        TaskManagerDbContext dbContext,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider,
        CancellationToken cancellationToken = default)
    {
        await CreateOrUpgradeSchemaAsync(dbContext, cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.Tasks.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
        await dbContext.Users.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
        await InsertDemoDataAsync(dbContext, passwordHasher, timeProvider, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static Task CreateOrUpgradeSchemaAsync(TaskManagerDbContext dbContext, CancellationToken cancellationToken)
        => dbContext.Database.MigrateAsync(cancellationToken);

    private static async Task InsertDemoDataAsync(
        TaskManagerDbContext dbContext,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var today  = DateOnly.FromDateTime(nowUtc);

        var demoUser = CreateDemoUser(DemoUserEmail, "Demo User", nowUtc, passwordHasher);
        var jane     = CreateDemoUser(SecondDemoUserEmail, "Jane Doe", nowUtc, passwordHasher);
        dbContext.Users.AddRange(demoUser, jane);

        dbContext.Tasks.AddRange(CreateNamedDemoTasks(demoUser.Id, jane.Id, today, nowUtc));
        dbContext.Tasks.AddRange(new DemoTaskHistoryGenerator(demoUser.Id, today, nowUtc).Generate());

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static Task<bool> DatabaseAlreadyHasUsersAsync(TaskManagerDbContext dbContext, CancellationToken cancellationToken)
        => dbContext.Users.IgnoreQueryFilters().AnyAsync(cancellationToken);

    private static User CreateDemoUser(string email, string fullName, DateTime nowUtc, IPasswordHasher passwordHasher)
    {
        var user = User.Create(email, fullName, nowUtc);
        user.SetPasswordHash(passwordHasher.Hash(DemoUsersPassword));
        return user;
    }

    private static TaskItem[] CreateNamedDemoTasks(Guid demoUserId, Guid janeUserId, DateOnly today, DateTime nowUtc)
    {
        var setUpRepository = TaskItem.Create(demoUserId, "Set up repository", "Create solution structure and CI pipeline.", today.AddDays(1), nowUtc);
        setUpRepository.ChangeStatus(TaskItemStatus.InProgress, nowUtc);
        setUpRepository.ChangeStatus(TaskItemStatus.Done, nowUtc);

        var writeUnitTests = TaskItem.Create(demoUserId, "Write unit tests", "Cover domain, services, repositories and API.", today.AddDays(3), nowUtc);
        writeUnitTests.ChangeStatus(TaskItemStatus.InProgress, nowUtc);

        var tenDaysAgo          = nowUtc.AddDays(-10);
        var overduePresentation = TaskItem.Create(demoUserId, "Prepare presentation", "Slides: user story, architecture, demo, GenAI.", today.AddDays(-5), tenDaysAgo);

        var readBookWithoutDueDate = TaskItem.Create(demoUserId, "Read Clean Architecture book", null, null, nowUtc);

        var janesPrivateTask = TaskItem.Create(janeUserId, "Jane's private task", "Demo user must NOT be able to see this.", today.AddDays(7), nowUtc);

        return [setUpRepository, writeUnitTests, overduePresentation, readBookWithoutDueDate, janesPrivateTask];
    }
}
