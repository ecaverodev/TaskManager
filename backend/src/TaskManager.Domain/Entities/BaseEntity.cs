namespace TaskManager.Domain.Entities;

public abstract class BaseEntity
{
    public Guid Id { get; protected set; }
}
