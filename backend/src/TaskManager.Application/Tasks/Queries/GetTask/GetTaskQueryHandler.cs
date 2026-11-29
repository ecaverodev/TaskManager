using TaskManager.Application.Abstractions;
using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Common;
using TaskManager.Application.Dtos;
using TaskManager.Application.Mappings;

namespace TaskManager.Application.Tasks.Queries.GetTask;

public sealed class GetTaskQueryHandler(
    ITaskReadRepository taskReadRepository,
    TimeProvider timeProvider) : IQueryHandler<GetTaskQuery, TaskDto>
{
    public async Task<TaskDto> Handle(GetTaskQuery query, CancellationToken cancellationToken)
    {
        var task = await taskReadRepository.FindOwnedTaskAsync(query.UserId, query.TaskId, cancellationToken);

        return task.ToDto(timeProvider.UtcToday());
    }
}
