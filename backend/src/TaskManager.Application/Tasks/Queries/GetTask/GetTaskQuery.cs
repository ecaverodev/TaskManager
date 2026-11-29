using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Dtos;

namespace TaskManager.Application.Tasks.Queries.GetTask;

public sealed record GetTaskQuery(Guid UserId, Guid TaskId) : IQuery<TaskDto>;
