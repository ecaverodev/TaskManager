using TaskManager.Application.Common;
using TaskManager.Application.Tasks.Commands.ChangeTaskStatus;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Application.Tests.Tasks;

public sealed class ChangeTaskStatusCommandHandlerTests : TaskHandlerTests
{
    private readonly ChangeTaskStatusCommandHandler _handler;

    public ChangeTaskStatusCommandHandlerTests() => _handler = new ChangeTaskStatusCommandHandler(TaskRepository, UnitOfWork, TimeProvider);

    [Fact]
    public async Task Handle_MovesAlongTheWorkflow_AndReturnsPreviousStatusAndNextAllowedStep()
    {
        var task = GivenExistingTask();

        var statusChange = await _handler.Handle(
            new ChangeTaskStatusCommand(OwnerId, task.Id, TaskItemStatus.InProgress), CancellationToken.None);

        statusChange.PreviousStatus.Should().Be(TaskItemStatus.Todo);
        statusChange.Task.Status.Should().Be(TaskItemStatus.InProgress);
        statusChange.Task.AllowedTransitions.Should().Equal(TaskItemStatus.Done);
        await ChangesWereSavedOnce();
    }

    [Fact]
    public async Task Handle_WithAnIllegalMove_ThrowsDomainException_AndSavesNothing()
    {
        var task = GivenExistingTask();

        var changeStatus = () => _handler.Handle(
            new ChangeTaskStatusCommand(OwnerId, task.Id, TaskItemStatus.Done), CancellationToken.None);

        await changeStatus.Should().ThrowAsync<DomainException>();
        await NothingWasSaved();
    }

    [Fact]
    public async Task Handle_WhenTheCallerIsNotTheOwner_ThrowsNotFound()
    {
        var task = GivenExistingTask();

        var changeStatus = () => _handler.Handle(
            new ChangeTaskStatusCommand(OtherUserId, task.Id, TaskItemStatus.InProgress), CancellationToken.None);

        await changeStatus.Should().ThrowAsync<NotFoundException>();
        task.Status.Should().Be(TaskItemStatus.Todo);
        await NothingWasSaved();
    }
}
