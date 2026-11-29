using TaskManager.Domain.Entities;

namespace TaskManager.Application.Dtos;

public sealed record TaskStatusChangeResult(TaskDto Task, TaskItemStatus PreviousStatus);
