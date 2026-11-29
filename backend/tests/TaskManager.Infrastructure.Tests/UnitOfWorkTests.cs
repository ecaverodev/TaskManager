using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Repositories;
using static TaskManager.Infrastructure.Tests.InfrastructureTestDatabase;

namespace TaskManager.Infrastructure.Tests;

[Collection(InfrastructureTestDatabaseCollection.Name)]
public sealed class UnitOfWorkTests(InfrastructureTestDatabase database)
{
    private readonly InfrastructureTestDatabase _database = database.Emptied();

    [Fact]
    public async Task Add_WithoutSaving_StoresNothing()
    {
        var user = await _database.AddUserAsync();

        await using (var writeContext = _database.CreateFreshDbContext())
            new TaskRepository(writeContext).Add(TaskItem.Create(user.Id, "never saved", null, null, Now));

        await using var readContext = _database.CreateFreshDbContext();
        (await readContext.Tasks.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task SaveChanges_StoresEverythingAddedThroughTheRepositoriesAtOnce()
    {
        var newUser = User.Create("mary@example.com", "Mary", Now);
        newUser.SetPasswordHash("hash");

        await using (var writeContext = _database.CreateFreshDbContext())
        {
            new UserRepository(writeContext).Add(newUser);
            new TaskRepository(writeContext).Add(TaskItem.Create(newUser.Id, "first task", null, null, Now));
            await new UnitOfWork(writeContext).SaveChangesAsync();
        }

        await using var readContext = _database.CreateFreshDbContext();
        (await readContext.Users.CountAsync()).Should().Be(1);
        (await readContext.Tasks.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task SaveChanges_WhenOneChangeIsRejected_StoresNoneOfThem()
    {
        var user          = await _database.AddUserAsync();
        var unknownUserId = Guid.NewGuid();

        await using (var writeContext = _database.CreateFreshDbContext())
        {
            var taskRepository = new TaskRepository(writeContext);
            taskRepository.Add(TaskItem.Create(user.Id, "valid task", null, null, Now));
            taskRepository.Add(TaskItem.Create(unknownUserId, "task of nobody", null, null, Now));

            var save = () => new UnitOfWork(writeContext).SaveChangesAsync();

            await save.Should().ThrowAsync<DbUpdateException>();
        }

        await using var readContext = _database.CreateFreshDbContext();
        (await readContext.Tasks.CountAsync()).Should().Be(0);
    }
}
