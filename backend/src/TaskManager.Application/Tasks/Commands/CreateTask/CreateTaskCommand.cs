using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Dtos;

namespace TaskManager.Application.Tasks.Commands.CreateTask;

public sealed record CreateTaskCommand(
    Guid UserId,
    string Title,
    string? Description,
    DateOnly? DueDate,
    DateOnly? StartDate = null) : ICommand<TaskDto>, ITaskDetails;
