using TaskManager.Domain.Entities;

namespace TaskManager.Application.Dtos;

public sealed record ChangeTaskStatusRequest(TaskItemStatus Status);
