using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Abstractions;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Persistence;

namespace TaskManager.Infrastructure.Repositories;

public sealed class TaskRepository(TaskManagerDbContext dbContext) : Repository<TaskItem>(dbContext), ITaskRepository
{
    public Task<TaskItem?> GetByIdAsync(Guid taskId, CancellationToken cancellationToken = default)
        => Entities
            .Include(task => task.StatusChanges.Where(statusChange => statusChange.IsCurrent))
            .FirstOrDefaultAsync(task => task.Id == taskId, cancellationToken);
}
