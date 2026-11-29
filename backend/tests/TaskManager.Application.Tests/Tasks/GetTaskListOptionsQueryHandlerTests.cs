using TaskManager.Application.Abstractions;
using TaskManager.Application.Tasks.Queries.GetTaskListOptions;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tests.Tasks;

public sealed class GetTaskListOptionsQueryHandlerTests : TaskHandlerTests
{
    [Fact]
    public async Task Handle_PublishesThePagingConfigurationAndTheEnumNames()
    {
        var handler = new GetTaskListOptionsQueryHandler(PagingOptions);

        var listOptions = await handler.Handle(new GetTaskListOptionsQuery(), CancellationToken.None);

        listOptions.PageSizes.Should().Equal(5, 10, 20, 50);
        listOptions.DefaultPageSize.Should().Be(10);
        listOptions.MaxPageSize.Should().Be(100);
        listOptions.Statuses.Should().Equal(TaskItemStatus.Todo, TaskItemStatus.InProgress, TaskItemStatus.Done);
        listOptions.Focuses.Should().Equal(TaskFocus.Open, TaskFocus.Todo, TaskFocus.InProgress, TaskFocus.Done, TaskFocus.Overdue);
    }
}
