using NSubstitute;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Dtos;
using TaskManager.Application.Tasks.Queries.GetTaskSummary;

namespace TaskManager.Application.Tests.Tasks;

public sealed class GetTaskSummaryQueryHandlerTests : TaskHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsTheCountsForTheFocus()
    {
        TaskReadRepository.CountByStatusAsync(OwnerId, TaskFocus.Overdue, Today, null, Arg.Any<CancellationToken>())
            .Returns(new TaskStatusCounts(Todo: 2, InProgress: 1, Done: 0, Overdue: 3));
        var handler = new GetTaskSummaryQueryHandler(TaskReadRepository, TimeProvider);

        var summary = await handler.Handle(new GetTaskSummaryQuery(OwnerId, TaskFocus.Overdue), CancellationToken.None);

        summary.Should().Be(new TaskSummaryDto(All: 3, Todo: 2, InProgress: 1, Done: 0, Overdue: 3));
    }

    [Fact]
    public async Task Handle_PassesTheTrimmedSearchText_SoTheCountsMatchTheList()
    {
        TaskReadRepository.CountByStatusAsync(OwnerId, null, Today, "milk", Arg.Any<CancellationToken>())
            .Returns(new TaskStatusCounts(Todo: 1, InProgress: 0, Done: 0, Overdue: 0));
        var handler = new GetTaskSummaryQueryHandler(TaskReadRepository, TimeProvider);

        var summary = await handler.Handle(new GetTaskSummaryQuery(OwnerId, Search: "  milk "), CancellationToken.None);

        summary.All.Should().Be(1);
    }
}
