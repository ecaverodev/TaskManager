using TaskManager.Application.Abstractions;
using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Common;
using TaskManager.Application.Dtos;

namespace TaskManager.Application.Tasks.Queries.GetTaskSummary;

public sealed class GetTaskSummaryQueryHandler(
    ITaskReadRepository taskReadRepository,
    TimeProvider timeProvider) : IQueryHandler<GetTaskSummaryQuery, TaskSummaryDto>
{
    public async Task<TaskSummaryDto> Handle(GetTaskSummaryQuery query, CancellationToken cancellationToken)
    {
        var searchText = TaskSearchText.TrimmedOrNullWhenBlank(query.Search);

        var counts = await taskReadRepository.CountByStatusAsync(
            query.UserId, query.Focus, timeProvider.UtcToday(), searchText, cancellationToken);

        return new TaskSummaryDto(counts.All, counts.Todo, counts.InProgress, counts.Done, counts.Overdue);
    }
}
