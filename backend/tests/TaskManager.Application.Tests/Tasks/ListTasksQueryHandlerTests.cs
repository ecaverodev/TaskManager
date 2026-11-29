using NSubstitute;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Tasks.Queries.ListTasks;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tests.Tasks;

public sealed class ListTasksQueryHandlerTests : TaskHandlerTests
{
    private readonly ListTasksQueryHandler _handler;

    public ListTasksQueryHandlerTests() => _handler = new ListTasksQueryHandler(TaskReadRepository, TimeProvider, PagingOptions);

    private void GivenRepositoryReturnsAnEmptyPage()
        => TaskReadRepository.ListPageAsync(default, default!, default, default, default, default)
            .ReturnsForAnyArgs(new TaskPage([], 0));

    [Fact]
    public async Task Handle_ReturnsThePageWithTotalsAndOverdueFlags()
    {
        var overdueTask = TaskItem.Create(OwnerId, "late", null, Today.AddDays(-1), Now.AddDays(-3));
        var onTimeTask  = TaskItem.Create(OwnerId, "fine", null, Today.AddDays(1), Now);
        TaskReadRepository.ListPageAsync(OwnerId, Arg.Any<TaskListFilter>(), Today, 10, 10, Arg.Any<CancellationToken>())
            .Returns(new TaskPage([overdueTask, onTimeTask], 25));

        var result = await _handler.Handle(new ListTasksQuery(OwnerId, Page: 2, PageSize: 10), CancellationToken.None);

        result.Page.Should().Be(2);
        result.PageSize.Should().Be(10);
        result.TotalCount.Should().Be(25);
        result.TotalPages.Should().Be(3);
        result.Items.Single(task => task.Title == "late").IsOverdue.Should().BeTrue();
        result.Items.Single(task => task.Title == "fine").IsOverdue.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_PassesTheFilters_AndComputesHowManyTasksToSkipFromThePage()
    {
        GivenRepositoryReturnsAnEmptyPage();
        var query = new ListTasksQuery(OwnerId, Page: 3, PageSize: 20, Status: TaskItemStatus.Done, Focus: TaskFocus.Open);

        await _handler.Handle(query, CancellationToken.None);

        await TaskReadRepository.Received(1).ListPageAsync(
            OwnerId, new TaskListFilter(TaskItemStatus.Done, TaskFocus.Open), Today, 40, 20, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("  milk ", "milk")]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public async Task Handle_PassesTheSearchTextTrimmed_AndNoneWhenBlank(string? typedText, string? expectedSearchText)
    {
        GivenRepositoryReturnsAnEmptyPage();

        await _handler.Handle(new ListTasksQuery(OwnerId, Search: typedText), CancellationToken.None);

        await TaskReadRepository.Received(1).ListPageAsync(
            OwnerId, new TaskListFilter(SearchText: expectedSearchText), Today, 0, 10, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithoutPageSize_UsesTheConfiguredDefault()
    {
        GivenRepositoryReturnsAnEmptyPage();

        var result = await _handler.Handle(new ListTasksQuery(OwnerId, Page: 2), CancellationToken.None);

        result.PageSize.Should().Be(10);
        await TaskReadRepository.Received(1).ListPageAsync(OwnerId, Arg.Any<TaskListFilter>(), Today, 10, 10, Arg.Any<CancellationToken>());
    }
}
