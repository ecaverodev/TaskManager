using TaskManager.Application.Abstractions;
using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Dtos;

namespace TaskManager.Application.Tasks.Queries.GetTaskSummary;

public sealed record GetTaskSummaryQuery(Guid UserId, TaskFocus? Focus = null, string? Search = null)
    : IQuery<TaskSummaryDto>, ITaskSearch;
