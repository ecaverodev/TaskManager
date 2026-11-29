using NSubstitute;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Common;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tests.Tasks;

public abstract class TaskHandlerTests
{
    protected readonly ITaskRepository TaskRepository         = Substitute.For<ITaskRepository>();
    protected readonly ITaskReadRepository TaskReadRepository = Substitute.For<ITaskReadRepository>();
    protected readonly IUnitOfWork UnitOfWork                 = Substitute.For<IUnitOfWork>();
    protected readonly FixedTimeProvider TimeProvider         = new();
    protected readonly TaskListPagingOptions PagingOptions    = new() { PageSizes = [5, 10, 20, 50], DefaultPageSize = 10, MaxPageSize = 100 };

    protected readonly Guid OwnerId     = Guid.NewGuid();
    protected readonly Guid OtherUserId = Guid.NewGuid();

    protected DateTime Now   => TimeProvider.Now.UtcDateTime;
    protected DateOnly Today => DateOnly.FromDateTime(Now);

    protected TaskItem GivenExistingTask()
    {
        var task = TaskItem.Create(OwnerId, "Existing", "desc", Today.AddDays(2), Now);
        TaskRepository.GetByIdAsync(task.Id, Arg.Any<CancellationToken>()).Returns(task);
        TaskReadRepository.FindByIdAsync(task.Id, Arg.Any<CancellationToken>()).Returns(task);
        return task;
    }

    protected Task NothingWasSaved() => UnitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);

    protected Task ChangesWereSavedOnce() => UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
}
