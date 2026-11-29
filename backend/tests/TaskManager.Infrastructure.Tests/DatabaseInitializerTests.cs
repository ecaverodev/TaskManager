using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Security;

namespace TaskManager.Infrastructure.Tests;

[Collection(InfrastructureTestDatabaseCollection.Name)]
public sealed class DatabaseInitializerTests(InfrastructureTestDatabase database)
{
    private readonly InfrastructureTestDatabase _database   = database.Emptied();
    private readonly IdentityPasswordHasher _passwordHasher = new();

    [Fact]
    public async Task ResetDemoData_DeletesEveryUserAndTask_AndInsertsTheDemoDataAgain()
    {
        await _database.AddUserAsync("someone-else@example.com");

        await using (var resetContext = _database.CreateFreshDbContext())
            await DatabaseInitializer.ResetDemoDataAsync(resetContext, _passwordHasher, TimeProvider.System);

        await using var assertContext = _database.CreateFreshDbContext();
        var emails                    = await assertContext.Users.Select(user => user.Email).ToListAsync();
        emails.Should().BeEquivalentTo(DatabaseInitializer.DemoUserEmail, DatabaseInitializer.SecondDemoUserEmail);
        (await assertContext.Tasks.CountAsync()).Should().BeGreaterThan(300);
    }

    [Fact]
    public async Task ResetDemoData_RunTwice_LeavesTheSameAmountOfData()
    {
        await using (var firstResetContext = _database.CreateFreshDbContext())
            await DatabaseInitializer.ResetDemoDataAsync(firstResetContext, _passwordHasher, TimeProvider.System);
        int taskCountAfterFirstReset;
        await using (var countContext = _database.CreateFreshDbContext())
            taskCountAfterFirstReset = await countContext.Tasks.CountAsync();

        await using (var secondResetContext = _database.CreateFreshDbContext())
            await DatabaseInitializer.ResetDemoDataAsync(secondResetContext, _passwordHasher, TimeProvider.System);

        await using var assertContext = _database.CreateFreshDbContext();
        (await assertContext.Users.CountAsync()).Should().Be(2);
        (await assertContext.Tasks.CountAsync()).Should().Be(taskCountAfterFirstReset);
    }

    [Theory]
    [InlineData("2026-11-27")]
    [InlineData("2026-11-28")]
    [InlineData("2026-11-29")]
    [InlineData("2027-03-03")]
    [InlineData("2028-02-29")]
    public async Task ResetDemoData_OnAnyDate_GivesTheDemoUserTheSameNumberOfTasks(string dateOfTheReset)
    {
        const int expectedDemoUserTaskCount  = 332;
        const int expectedCompletedTaskCount = 301;
        var clockFixedOnThatDate = new FixedTimeProvider(DateTimeOffset.Parse($"{dateOfTheReset}T10:00:00Z"));

        await using (var resetContext = _database.CreateFreshDbContext())
            await DatabaseInitializer.ResetDemoDataAsync(resetContext, _passwordHasher, clockFixedOnThatDate);

        await using var assertContext = _database.CreateFreshDbContext();
        var demoUserId = await assertContext.Users
            .Where(user => user.Email == DatabaseInitializer.DemoUserEmail)
            .Select(user => user.Id)
            .SingleAsync();
        var demoUserTasks = assertContext.Tasks.Where(task => task.UserId == demoUserId);
        (await demoUserTasks.CountAsync()).Should().Be(expectedDemoUserTaskCount);
        (await demoUserTasks.CountAsync(task => task.Status == TaskItemStatus.Done)).Should().Be(expectedCompletedTaskCount);
    }

    private sealed class FixedTimeProvider(DateTimeOffset fixedNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => fixedNow;
    }
}
