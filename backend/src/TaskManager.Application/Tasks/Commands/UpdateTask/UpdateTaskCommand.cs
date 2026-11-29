using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Dtos;

namespace TaskManager.Application.Tasks.Commands.UpdateTask;

public sealed record UpdateTaskCommand(
    Guid UserId,
    Guid TaskId,
    string Title,
    string? Description,
    DateOnly? DueDate,
    DateOnly? StartDate = null) : ICommand<TaskDto>, ITaskDetails;
