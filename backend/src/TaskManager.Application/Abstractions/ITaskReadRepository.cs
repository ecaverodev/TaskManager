using TaskManager.Domain.Entities;

namespace TaskManager.Application.Abstractions;

public interface ITaskReadRepository
{
    Task<TaskItem?> FindByIdAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<TaskPage> ListPageAsync(Guid userId, TaskListFilter filter, DateOnly today, int skip, int take, CancellationToken cancellationToken = default);
    Task<TaskStatusCounts> CountByStatusAsync(Guid userId, TaskFocus? focus, DateOnly today, string? searchText = null, CancellationToken cancellationToken = default);
}
