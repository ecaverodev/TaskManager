using NSubstitute;
using TaskManager.Application.Tasks.Commands.CreateTask;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Application.Tests.Tasks;

public sealed class CreateTaskCommandHandlerTests : TaskHandlerTests
{
    private readonly CreateTaskCommandHandler _handler;

    public CreateTaskCommandHandlerTests() => _handler = new CreateTaskCommandHandler(TaskRepository, UnitOfWork, TimeProvider);

    [Fact]
    public async Task Handle_AddsTheTaskForTheCaller_SavesOnce_AndReturnsIt()
    {
        var command = new CreateTaskCommand(OwnerId, "New task", "details", Today.AddDays(1));

        var createdTask = await _handler.Handle(command, CancellationToken.None);

        createdTask.Title.Should().Be("New task");
        createdTask.Status.Should().Be(TaskItemStatus.Todo);
        createdTask.IsOverdue.Should().BeFalse();
        TaskRepository.Received(1).Add(Arg.Is<TaskItem>(task => task.UserId == OwnerId && task.Title == "New task"));
        await ChangesWereSavedOnce();
    }

    [Fact]
    public async Task Handle_WithDataThatBreaksADomainRule_ThrowsAndSavesNothing()
    {
        var createTask = () => _handler.Handle(new CreateTaskCommand(OwnerId, "", null, null), CancellationToken.None);

        await createTask.Should().ThrowAsync<DomainException>();
        TaskRepository.DidNotReceiveWithAnyArgs().Add(default!);
        await NothingWasSaved();
    }
}
