using TaskManager.Application.Abstractions;
using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Common;
using TaskManager.Application.Dtos;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tasks.Queries.GetTaskListOptions;

public sealed class GetTaskListOptionsQueryHandler(TaskListPagingOptions pagingOptions)
    : IQueryHandler<GetTaskListOptionsQuery, TaskListOptionsDto>
{
    public Task<TaskListOptionsDto> Handle(GetTaskListOptionsQuery query, CancellationToken cancellationToken)
        => Task.FromResult(new TaskListOptionsDto(
            pagingOptions.PageSizes,
            pagingOptions.DefaultPageSize,
            pagingOptions.MaxPageSize,
            Enum.GetValues<TaskItemStatus>(),
            Enum.GetValues<TaskFocus>()));
}
