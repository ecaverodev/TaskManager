using TaskManager.Domain.Entities;

namespace TaskManager.Application.Abstractions;

public interface ITaskRepository : IRepository<TaskItem>
{
    Task<TaskItem?> GetByIdAsync(Guid taskId, CancellationToken cancellationToken = default);
}
