using TaskManager.Application.Abstractions;
using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Common;
using TaskManager.Application.Dtos;
using TaskManager.Application.Mappings;

namespace TaskManager.Application.Tasks.Queries.ListTasks;

public sealed class ListTasksQueryHandler(
    ITaskReadRepository taskReadRepository,
    TimeProvider timeProvider,
    TaskListPagingOptions pagingOptions) : IQueryHandler<ListTasksQuery, PagedResult<TaskDto>>
{
    public async Task<PagedResult<TaskDto>> Handle(ListTasksQuery query, CancellationToken cancellationToken)
    {
        var pageSize    = query.PageSize ?? pagingOptions.DefaultPageSize;
        var tasksToSkip = (query.Page - 1) * pageSize;
        var today       = timeProvider.UtcToday();
        var filter      = new TaskListFilter(query.Status, query.Focus, TaskSearchText.TrimmedOrNullWhenBlank(query.Search));

        var taskPage = await taskReadRepository.ListPageAsync(query.UserId, filter, today, tasksToSkip, pageSize, cancellationToken);

        return new PagedResult<TaskDto>(
            taskPage.Items.Select(task => task.ToDto(today)).ToList(), query.Page, pageSize, taskPage.TotalCount);
    }
}
