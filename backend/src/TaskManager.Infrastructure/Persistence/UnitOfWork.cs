using TaskManager.Application.Abstractions;

namespace TaskManager.Infrastructure.Persistence;

public sealed class UnitOfWork(TaskManagerDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => dbContext.SaveChangesAsync(cancellationToken);
}
