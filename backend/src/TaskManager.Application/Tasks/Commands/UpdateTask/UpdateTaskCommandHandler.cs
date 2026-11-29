using TaskManager.Application.Abstractions;
using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Common;
using TaskManager.Application.Dtos;
using TaskManager.Application.Mappings;

namespace TaskManager.Application.Tasks.Commands.UpdateTask;

public sealed class UpdateTaskCommandHandler(
    ITaskRepository taskRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<UpdateTaskCommand, TaskDto>
{
    public async Task<TaskDto> Handle(UpdateTaskCommand command, CancellationToken cancellationToken)
    {
        var task   = await taskRepository.GetOwnedTaskAsync(command.UserId, command.TaskId, cancellationToken);
        var nowUtc = timeProvider.UtcNow();

        task.Update(command.Title, command.Description, command.DueDate, nowUtc, command.StartDate);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return task.ToDtoAsOf(nowUtc);
    }
}
