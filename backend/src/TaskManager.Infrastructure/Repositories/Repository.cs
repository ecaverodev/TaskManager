using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Abstractions;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Persistence;

namespace TaskManager.Infrastructure.Repositories;

public abstract class Repository<TEntity>(TaskManagerDbContext dbContext) : IRepository<TEntity>
    where TEntity : BaseEntity
{
    protected DbSet<TEntity> Entities { get; } = dbContext.Set<TEntity>();

    protected IQueryable<TEntity> EntitiesForReadingOnly => Entities.AsNoTracking();

    public void Add(TEntity entity) => Entities.Add(entity);
}
