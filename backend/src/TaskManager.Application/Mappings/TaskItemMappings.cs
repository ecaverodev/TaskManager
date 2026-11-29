using TaskManager.Application.Dtos;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Mappings;

internal static class TaskItemMappings
{
    public static TaskDto ToDto(this TaskItem task, DateOnly today) => new(
        task.Id, task.Title, task.Description, task.Status, task.StartDate, task.DueDate, task.IsOverdue(today),
        task.AllowedTransitions, task.CreatedAtUtc, task.UpdatedAtUtc);

    public static TaskDto ToDtoAsOf(this TaskItem task, DateTime nowUtc) => task.ToDto(DateOnly.FromDateTime(nowUtc));
}
