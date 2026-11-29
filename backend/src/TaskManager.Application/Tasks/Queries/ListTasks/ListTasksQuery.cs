using TaskManager.Application.Abstractions;
using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Dtos;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tasks.Queries.ListTasks;

public sealed record ListTasksQuery(
    Guid UserId,
    int Page = 1,
    int? PageSize = null,
    TaskItemStatus? Status = null,
    TaskFocus? Focus = null,
    string? Search = null) : IQuery<PagedResult<TaskDto>>, ITaskSearch;
