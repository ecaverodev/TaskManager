using TaskManager.Application.Abstractions;
using TaskManager.Application.Abstractions.Messaging;
using TaskManager.Application.Common;
using TaskManager.Application.Dtos;
using TaskManager.Application.Mappings;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tasks.Commands.CreateTask;

public sealed class CreateTaskCommandHandler(
    ITaskRepository taskRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CreateTaskCommand, TaskDto>
{
    public async Task<TaskDto> Handle(CreateTaskCommand command, CancellationToken cancellationToken)
    {
        var nowUtc = timeProvider.UtcNow();

        var task = TaskItem.Create(command.UserId, command.Title, command.Description, command.DueDate, nowUtc, command.StartDate);
        taskRepository.Add(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return task.ToDtoAsOf(nowUtc);
    }
}
