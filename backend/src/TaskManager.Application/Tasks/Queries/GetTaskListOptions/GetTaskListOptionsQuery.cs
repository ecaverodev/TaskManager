using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Dtos;

namespace TaskManager.Application.Tasks.Queries.GetTaskListOptions;

public sealed record GetTaskListOptionsQuery : IQuery<TaskListOptionsDto>;
