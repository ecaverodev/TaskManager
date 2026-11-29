using TaskManager.Application.Abstractions.Messaging;

namespace TaskManager.Application.Tasks.Commands.DeleteTask;

public sealed record DeleteTaskCommand(Guid UserId, Guid TaskId) : ICommand;
