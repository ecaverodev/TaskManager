using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Dtos;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tasks.Commands.ChangeTaskStatus;

public sealed record ChangeTaskStatusCommand(Guid UserId, Guid TaskId, TaskItemStatus Status)
    : ICommand<TaskStatusChangeResult>;
