using TaskManager.Application.Abstractions;
using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Common;
using TaskManager.Application.Dtos;
using TaskManager.Application.Mappings;

namespace TaskManager.Application.Tasks.Commands.ChangeTaskStatus;

public sealed class ChangeTaskStatusCommandHandler(
    ITaskRepository taskRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<ChangeTaskStatusCommand, TaskStatusChangeResult>
{
    public async Task<TaskStatusChangeResult> Handle(ChangeTaskStatusCommand command, CancellationToken cancellationToken)
    {
        var task           = await taskRepository.GetOwnedTaskAsync(command.UserId, command.TaskId, cancellationToken);
        var nowUtc         = timeProvider.UtcNow();
        var previousStatus = task.Status;

        task.ChangeStatus(command.Status, nowUtc);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new TaskStatusChangeResult(task.ToDtoAsOf(nowUtc), previousStatus);
    }
}
