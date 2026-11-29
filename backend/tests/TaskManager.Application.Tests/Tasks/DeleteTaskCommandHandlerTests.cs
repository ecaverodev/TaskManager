using TaskManager.Application.Common;
using TaskManager.Application.Tasks.Commands.DeleteTask;

namespace TaskManager.Application.Tests.Tasks;

public sealed class DeleteTaskCommandHandlerTests : TaskHandlerTests
{
    private readonly DeleteTaskCommandHandler _handler;

    public DeleteTaskCommandHandlerTests() => _handler = new DeleteTaskCommandHandler(TaskRepository, UnitOfWork, TimeProvider);

    [Fact]
    public async Task Handle_MarksTheOwnedTaskAsDeleted_AndSavesOnce()
    {
        var task = GivenExistingTask();

        await _handler.Handle(new DeleteTaskCommand(OwnerId, task.Id), CancellationToken.None);

        task.IsActive.Should().BeFalse();
        task.DeletedBy.Should().Be(OwnerId);
        task.DeletedAtUtc.Should().Be(Now);
        await ChangesWereSavedOnce();
    }

    [Fact]
    public async Task Handle_WhenTheCallerIsNotTheOwner_ThrowsNotFound_AndDeletesNothing()
    {
        var task = GivenExistingTask();

        var deleteTask = () => _handler.Handle(new DeleteTaskCommand(OtherUserId, task.Id), CancellationToken.None);

        await deleteTask.Should().ThrowAsync<NotFoundException>();
        task.IsActive.Should().BeTrue();
        await NothingWasSaved();
    }
}
