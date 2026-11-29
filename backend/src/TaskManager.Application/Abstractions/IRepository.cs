using TaskManager.Domain.Entities;

namespace TaskManager.Application.Abstractions;

public interface IRepository<in TEntity>
    where TEntity : BaseEntity
{
    void Add(TEntity entity);
}
