using TaskManager.Application.Common;
using TaskManager.Application.Tasks.Commands.UpdateTask;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tests.Tasks;

public sealed class UpdateTaskCommandHandlerTests : TaskHandlerTests
{
    private readonly UpdateTaskCommandHandler _handler;

    public UpdateTaskCommandHandlerTests() => _handler = new UpdateTaskCommandHandler(TaskRepository, UnitOfWork, TimeProvider);

    [Fact]
    public async Task Handle_UpdatesTheOwnedTask_WithoutChangingItsStatus_AndSavesOnce()
    {
        var task         = GivenExistingTask();
        TimeProvider.Now = TimeProvider.Now.AddHours(1);
        var command      = new UpdateTaskCommand(OwnerId, task.Id, "Renamed", null, task.DueDate, StartDate: Today.AddDays(1));

        var updatedTask = await _handler.Handle(command, CancellationToken.None);

        updatedTask.Title.Should().Be("Renamed");
        updatedTask.StartDate.Should().Be(Today.AddDays(1));
        updatedTask.Status.Should().Be(TaskItemStatus.Todo);
        updatedTask.UpdatedAtUtc.Should().Be(Now);
        await ChangesWereSavedOnce();
    }

    [Fact]
    public async Task Handle_WhenTheCallerIsNotTheOwner_ThrowsNotFound_AndChangesNothing()
    {
        var task = GivenExistingTask();

        var updateTask = () => _handler.Handle(new UpdateTaskCommand(OtherUserId, task.Id, "Hacked", null, null), CancellationToken.None);

        await updateTask.Should().ThrowAsync<NotFoundException>();
        task.Title.Should().Be("Existing");
        await NothingWasSaved();
    }

    [Fact]
    public async Task Handle_WhenTheTaskDoesNotExist_ThrowsNotFound()
    {
        var updateTask = () => _handler.Handle(new UpdateTaskCommand(OwnerId, Guid.NewGuid(), "Ghost", null, null), CancellationToken.None);

        await updateTask.Should().ThrowAsync<NotFoundException>();
        await NothingWasSaved();
    }
}
