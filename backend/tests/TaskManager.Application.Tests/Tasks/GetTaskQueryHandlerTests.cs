using TaskManager.Application.Common;
using TaskManager.Application.Tasks.Queries.GetTask;

namespace TaskManager.Application.Tests.Tasks;

public sealed class GetTaskQueryHandlerTests : TaskHandlerTests
{
    private readonly GetTaskQueryHandler _handler;

    public GetTaskQueryHandlerTests() => _handler = new GetTaskQueryHandler(TaskReadRepository, TimeProvider);

    [Fact]
    public async Task Handle_ReturnsTheOwnedTask_WithoutSavingAnything()
    {
        var task = GivenExistingTask();

        var foundTask = await _handler.Handle(new GetTaskQuery(OwnerId, task.Id), CancellationToken.None);

        foundTask.Id.Should().Be(task.Id);
        await NothingWasSaved();
    }

    [Fact]
    public async Task Handle_WhenTheTaskDoesNotExist_ThrowsNotFound()
    {
        var getTask = () => _handler.Handle(new GetTaskQuery(OwnerId, Guid.NewGuid()), CancellationToken.None);

        await getTask.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenTheTaskBelongsToAnotherUser_ThrowsNotFound()
    {
        var task = GivenExistingTask();

        var getTask = () => _handler.Handle(new GetTaskQuery(OtherUserId, task.Id), CancellationToken.None);

        await getTask.Should().ThrowAsync<NotFoundException>();
    }
}
