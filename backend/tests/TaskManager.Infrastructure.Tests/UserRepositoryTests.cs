using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Repositories;
using static TaskManager.Infrastructure.Tests.InfrastructureTestDatabase;

namespace TaskManager.Infrastructure.Tests;

[Collection(InfrastructureTestDatabaseCollection.Name)]
public class UserRepositoryTests(InfrastructureTestDatabase database)
{
    private readonly InfrastructureTestDatabase _database = database.Emptied();

    [Fact]
    public async Task Add_ThenSave_ThenUserCanBeFoundByIdAndByEmail()
    {
        var user = User.Create("john@example.com", "John", Now);
        user.SetPasswordHash("hash");

        await using (var writeContext = _database.CreateFreshDbContext())
        {
            new UserRepository(writeContext).Add(user);
            await new UnitOfWork(writeContext).SaveChangesAsync();
        }

        await using var readContext = _database.CreateFreshDbContext();
        var userRepository          = new UserRepository(readContext);

        (await userRepository.GetByIdAsync(user.Id))!.Email.Should().Be("john@example.com");
        (await userRepository.GetByEmailAsync("john@example.com"))!.Id.Should().Be(user.Id);
        (await userRepository.ExistsByEmailAsync("john@example.com")).Should().BeTrue();
        (await userRepository.ExistsByEmailAsync("nobody@example.com")).Should().BeFalse();
    }

    [Fact]
    public async Task Add_DuplicateEmail_IsRejectedByUniqueIndexOnSave()
    {
        await _database.AddUserAsync("john@example.com");

        var duplicateUser = User.Create("john@example.com", "Other John", Now);
        duplicateUser.SetPasswordHash("hash");

        await using var dbContext = _database.CreateFreshDbContext();
        new UserRepository(dbContext).Add(duplicateUser);
        var addDuplicate = () => new UnitOfWork(dbContext).SaveChangesAsync();

        await addDuplicate.Should().ThrowAsync<DbUpdateException>();
    }
}
