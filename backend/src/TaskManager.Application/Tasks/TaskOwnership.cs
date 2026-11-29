using TaskManager.Application.Abstractions;
using TaskManager.Application.Common;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tasks;

internal static class TaskOwnership
{
    public static async Task<TaskItem> GetOwnedTaskAsync(
        this ITaskRepository taskRepository, Guid userId, Guid taskId, CancellationToken cancellationToken)
        => OrThrowNotFoundUnlessOwnedBy(await taskRepository.GetByIdAsync(taskId, cancellationToken), userId, taskId);

    public static async Task<TaskItem> FindOwnedTaskAsync(
        this ITaskReadRepository taskReadRepository, Guid userId, Guid taskId, CancellationToken cancellationToken)
        => OrThrowNotFoundUnlessOwnedBy(await taskReadRepository.FindByIdAsync(taskId, cancellationToken), userId, taskId);

    private static TaskItem OrThrowNotFoundUnlessOwnedBy(TaskItem? task, Guid userId, Guid taskId)
        => task is not null && task.IsOwnedBy(userId)
            ? task
            : throw new NotFoundException($"Task '{taskId}' was not found.");
}
