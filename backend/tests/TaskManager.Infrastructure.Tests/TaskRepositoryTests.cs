using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Abstractions;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Repositories;
using static TaskManager.Infrastructure.Tests.InfrastructureTestDatabase;

namespace TaskManager.Infrastructure.Tests;

[Collection(InfrastructureTestDatabaseCollection.Name)]
public class TaskRepositoryTests(InfrastructureTestDatabase database)
{
    private readonly InfrastructureTestDatabase _database = database.Emptied();

    private async Task SaveTasksAsync(params TaskItem[] tasks)
    {
        await using var dbContext = _database.CreateFreshDbContext();
        var taskRepository        = new TaskRepository(dbContext);
        foreach (var task in tasks)
            taskRepository.Add(task);
        await new UnitOfWork(dbContext).SaveChangesAsync();
    }

    private static TaskItem MovedThroughWorkflowTo(TaskItem newTask, TaskItemStatus targetStatus)
    {
        if (targetStatus is TaskItemStatus.InProgress or TaskItemStatus.Done)
            newTask.ChangeStatus(TaskItemStatus.InProgress, Now);
        if (targetStatus is TaskItemStatus.Done)
            newTask.ChangeStatus(TaskItemStatus.Done, Now);
        return newTask;
    }

    private static TaskItem OverdueTask(Guid userId, string title) =>
        TaskItem.Create(userId, title, null, Today.AddDays(-2), Now.AddDays(-5));

    [Fact]
    public async Task Add_ThenSave_ThenGetByIdAsync_RoundTripsAllFields()
    {
        var user = await _database.AddUserAsync();
        var task = TaskItem.Create(user.Id, "Title", "Desc", Today.AddDays(3), Now);

        await SaveTasksAsync(task);

        await using var readContext = _database.CreateFreshDbContext();
        var loadedTask              = await new TaskRepository(readContext).GetByIdAsync(task.Id);

        loadedTask.Should().NotBeNull();
        loadedTask!.Title.Should().Be("Title");
        loadedTask.Description.Should().Be("Desc");
        loadedTask.Status.Should().Be(TaskItemStatus.Todo);
        loadedTask.DueDate.Should().Be(Today.AddDays(3));
        loadedTask.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ReturnsNull()
    {
        await using var dbContext = _database.CreateFreshDbContext();
        (await new TaskRepository(dbContext).GetByIdAsync(Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task ListPageAsync_ReturnsOnlyThatUsersTasks_SortedByDueDateWithNullsLast()
    {
        var john = await _database.AddUserAsync("john@example.com");
        var jane = await _database.AddUserAsync("jane@example.com");
        await SaveTasksAsync(
            TaskItem.Create(john.Id, "no-date", null, null, Now),
            TaskItem.Create(john.Id, "later", null, Today.AddDays(5), Now),
            TaskItem.Create(john.Id, "sooner", null, Today.AddDays(1), Now),
            TaskItem.Create(jane.Id, "jane-only", null, null, Now));

        await using var readContext = _database.CreateFreshDbContext();
        var taskPage                = await new TaskReadRepository(readContext).ListPageAsync(john.Id, new TaskListFilter(), Today, skip: 0, take: 10);

        taskPage.Items.Select(task => task.Title).Should().Equal("sooner", "later", "no-date");
        taskPage.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task ListPageAsync_PutsOpenTasksFirst_ThenCompletedHistory_MostRecentFirst()
    {
        var user = await _database.AddUserAsync();
        await SaveTasksAsync(
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "done last month", null, Today.AddDays(-30), Now.AddDays(-40)), TaskItemStatus.Done),
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "done yesterday", null, Today.AddDays(-1), Now.AddDays(-5)), TaskItemStatus.Done),
            TaskItem.Create(user.Id, "open, no date", null, null, Now),
            TaskItem.Create(user.Id, "open next week", null, Today.AddDays(7), Now),
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "doing tomorrow", null, Today.AddDays(1), Now), TaskItemStatus.InProgress));

        await using var readContext = _database.CreateFreshDbContext();
        var taskPage                = await new TaskReadRepository(readContext).ListPageAsync(user.Id, new TaskListFilter(), Today, 0, 10);

        taskPage.Items.Select(task => task.Title).Should().Equal(
            "doing tomorrow", "open next week", "open, no date", "done yesterday", "done last month");
    }

    [Fact]
    public async Task ListPageAsync_SkipsAndTakes_InSortOrder_WithTotalOfAllMatches()
    {
        var user = await _database.AddUserAsync();
        await SaveTasksAsync(Enumerable.Range(1, 7)
            .Select(dayOffset => TaskItem.Create(user.Id, $"t{dayOffset}", null, Today.AddDays(dayOffset), Now)).ToArray());

        await using var readContext = _database.CreateFreshDbContext();
        var taskPage                = await new TaskReadRepository(readContext).ListPageAsync(user.Id, new TaskListFilter(), Today, skip: 3, take: 3);

        taskPage.Items.Select(task => task.Title).Should().Equal("t4", "t5", "t6");
        taskPage.TotalCount.Should().Be(7);
    }

    [Fact]
    public async Task ListPageAsync_FiltersByStatus()
    {
        var user = await _database.AddUserAsync();
        await SaveTasksAsync(
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "done", null, null, Now), TaskItemStatus.Done),
            TaskItem.Create(user.Id, "todo", null, null, Now));

        await using var readContext = _database.CreateFreshDbContext();
        var taskPage                = await new TaskReadRepository(readContext).ListPageAsync(user.Id, new TaskListFilter(Status: TaskItemStatus.Done), Today, 0, 10);

        taskPage.Items.Should().ContainSingle().Which.Title.Should().Be("done");
        taskPage.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task ListPageAsync_FocusOverdue_ReturnsOnlyPastDueTasksThatAreNotDone()
    {
        var user = await _database.AddUserAsync();
        await SaveTasksAsync(
            OverdueTask(user.Id, "late"),
            MovedThroughWorkflowTo(OverdueTask(user.Id, "late-but-done"), TaskItemStatus.Done),
            TaskItem.Create(user.Id, "future", null, Today.AddDays(3), Now),
            TaskItem.Create(user.Id, "no-date", null, null, Now));

        await using var readContext = _database.CreateFreshDbContext();
        var taskPage                = await new TaskReadRepository(readContext).ListPageAsync(user.Id, new TaskListFilter(Focus: TaskFocus.Overdue), Today, 0, 10);

        taskPage.Items.Should().ContainSingle().Which.Title.Should().Be("late");
    }

    [Fact]
    public async Task ListPageAsync_FocusOpen_CombinedWithStatus_NarrowsBoth()
    {
        var user = await _database.AddUserAsync();
        await SaveTasksAsync(
            TaskItem.Create(user.Id, "todo", null, null, Now),
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "doing", null, null, Now), TaskItemStatus.InProgress),
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "done", null, null, Now), TaskItemStatus.Done));

        await using var readContext = _database.CreateFreshDbContext();
        var taskRepository          = new TaskReadRepository(readContext);

        (await taskRepository.ListPageAsync(user.Id, new TaskListFilter(Focus: TaskFocus.Open), Today, 0, 10))
            .Items.Select(task => task.Title).Should().BeEquivalentTo("todo", "doing");
        (await taskRepository.ListPageAsync(user.Id, new TaskListFilter(TaskItemStatus.InProgress, TaskFocus.Open), Today, 0, 10))
            .Items.Should().ContainSingle().Which.Title.Should().Be("doing");
        (await taskRepository.ListPageAsync(user.Id, new TaskListFilter(TaskItemStatus.Done, TaskFocus.Open), Today, 0, 10))
            .TotalCount.Should().Be(0);
    }

    [Theory]
    [InlineData("report", new[] { "Quarterly REPORT", "Call the bank" })]
    [InlineData("BANK", new[] { "Call the bank" })]
    [InlineData("nothing like this", new string[0])]
    public async Task ListPageAsync_SearchText_MatchesTitleOrDescription_IgnoringCase(string searchText, string[] expectedTitles)
    {
        var user = await _database.AddUserAsync();
        await SaveTasksAsync(
            TaskItem.Create(user.Id, "Quarterly REPORT", null, null, Now),
            TaskItem.Create(user.Id, "Call the bank", "Ask for the yearly report", null, Now),
            TaskItem.Create(user.Id, "Buy milk", null, null, Now));

        await using var readContext = _database.CreateFreshDbContext();
        var taskPage                = await new TaskReadRepository(readContext).ListPageAsync(user.Id, new TaskListFilter(SearchText: searchText), Today, 0, 10);

        taskPage.Items.Select(task => task.Title).Should().BeEquivalentTo(expectedTitles);
        taskPage.TotalCount.Should().Be(expectedTitles.Length);
    }

    [Theory]
    [InlineData("50%", "Save 50% of the budget")]
    [InlineData("a_b", "Rename a_b file")]
    [InlineData("[x]", "Tick [x] box")]
    [InlineData(@"c:\temp", @"Clean c:\temp")]
    public async Task ListPageAsync_SearchText_TreatsWildcardCharactersAsPlainText(string searchText, string onlyMatchingTitle)
    {
        var user = await _database.AddUserAsync();
        await SaveTasksAsync(
            TaskItem.Create(user.Id, "Save 50% of the budget", null, null, Now),
            TaskItem.Create(user.Id, "Save 500 of the budget", null, null, Now),
            TaskItem.Create(user.Id, "Rename a_b file", null, null, Now),
            TaskItem.Create(user.Id, "Rename axb file", null, null, Now),
            TaskItem.Create(user.Id, "Tick [x] box", null, null, Now),
            TaskItem.Create(user.Id, "Tick x box", null, null, Now),
            TaskItem.Create(user.Id, @"Clean c:\temp", null, null, Now));

        await using var readContext = _database.CreateFreshDbContext();
        var taskPage                = await new TaskReadRepository(readContext).ListPageAsync(user.Id, new TaskListFilter(SearchText: searchText), Today, 0, 10);

        taskPage.Items.Should().ContainSingle().Which.Title.Should().Be(onlyMatchingTitle);
    }

    [Fact]
    public async Task ListPageAsync_SearchText_CombinedWithStatusAndFocus_NarrowsAll()
    {
        var user = await _database.AddUserAsync();
        await SaveTasksAsync(
            TaskItem.Create(user.Id, "report to write", null, null, Now),
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "report in review", null, null, Now), TaskItemStatus.InProgress),
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "report sent", null, null, Now), TaskItemStatus.Done),
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "meeting in review", null, null, Now), TaskItemStatus.InProgress));

        await using var readContext = _database.CreateFreshDbContext();
        var taskPage = await new TaskReadRepository(readContext).ListPageAsync(
            user.Id, new TaskListFilter(TaskItemStatus.InProgress, TaskFocus.Open, "report"), Today, 0, 10);

        taskPage.Items.Should().ContainSingle().Which.Title.Should().Be("report in review");
    }

    [Fact]
    public async Task CountByStatusAsync_WithSearchText_CountsOnlyTheMatchingTasks()
    {
        var user = await _database.AddUserAsync();
        await SaveTasksAsync(
            TaskItem.Create(user.Id, "report to write", null, null, Now),
            OverdueTask(user.Id, "late report"),
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "report sent", null, null, Now), TaskItemStatus.Done),
            TaskItem.Create(user.Id, "buy milk", null, null, Now));

        await using var readContext = _database.CreateFreshDbContext();
        var counts                  = await new TaskReadRepository(readContext).CountByStatusAsync(user.Id, focus: null, Today, "report");

        counts.Should().Be(new TaskStatusCounts(Todo: 2, InProgress: 0, Done: 1, Overdue: 1));
    }

    [Fact]
    public async Task CountByStatusAsync_CountsPerStatusAndOverdue_OnlyForThatUser()
    {
        var user      = await _database.AddUserAsync("john@example.com");
        var otherUser = await _database.AddUserAsync("other@example.com");
        await SaveTasksAsync(
            TaskItem.Create(user.Id, "todo", null, null, Now),
            OverdueTask(user.Id, "overdue todo"),
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "doing", null, null, Now), TaskItemStatus.InProgress),
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "done", null, null, Now), TaskItemStatus.Done),
            TaskItem.Create(otherUser.Id, "not mine", null, null, Now));

        await using var readContext = _database.CreateFreshDbContext();
        var counts                  = await new TaskReadRepository(readContext).CountByStatusAsync(user.Id, focus: null, Today);

        counts.Should().Be(new TaskStatusCounts(Todo: 2, InProgress: 1, Done: 1, Overdue: 1));
    }

    [Fact]
    public async Task CountByStatusAsync_WithFocus_CountsOnlyInsideTheFocus()
    {
        var user = await _database.AddUserAsync();
        await SaveTasksAsync(
            OverdueTask(user.Id, "late todo"),
            MovedThroughWorkflowTo(OverdueTask(user.Id, "late doing"), TaskItemStatus.InProgress),
            TaskItem.Create(user.Id, "fine", null, Today.AddDays(1), Now),
            MovedThroughWorkflowTo(TaskItem.Create(user.Id, "done", null, null, Now), TaskItemStatus.Done));

        await using var readContext = _database.CreateFreshDbContext();
        var counts                  = await new TaskReadRepository(readContext).CountByStatusAsync(user.Id, TaskFocus.Overdue, Today);

        counts.Should().Be(new TaskStatusCounts(Todo: 1, InProgress: 1, Done: 0, Overdue: 2));
    }

    [Fact]
    public async Task Save_AfterChangingATrackedTask_PersistsChangedFieldsIncludingStartDate()
    {
        var user = await _database.AddUserAsync();
        var task = TaskItem.Create(user.Id, "before", null, null, Now);
        await SaveTasksAsync(task);

        await using (var updateContext = _database.CreateFreshDbContext())
        {
            var taskRepository = new TaskRepository(updateContext);
            var trackedTask    = await taskRepository.GetByIdAsync(task.Id);
            trackedTask!.Update("after", "now with description", Today.AddDays(9), Now.AddHours(1), startDate: Today.AddDays(2));
            trackedTask.ChangeStatus(TaskItemStatus.InProgress, Now.AddHours(1));
            await new UnitOfWork(updateContext).SaveChangesAsync();
        }

        await using var readContext = _database.CreateFreshDbContext();
        var loadedTask              = await new TaskRepository(readContext).GetByIdAsync(task.Id);
        loadedTask!.Title.Should().Be("after");
        loadedTask.StartDate.Should().Be(Today.AddDays(2));
        loadedTask.DueDate.Should().Be(Today.AddDays(9));
        loadedTask.Status.Should().Be(TaskItemStatus.InProgress);
        loadedTask.UpdatedAtUtc.Should().Be(Now.AddHours(1));
    }

    [Fact]
    public async Task Save_AfterStatusChanges_StoresOneHistoryRowPerMove()
    {
        var user = await _database.AddUserAsync();
        var task = TaskItem.Create(user.Id, "tracked moves", null, null, Now);
        await SaveTasksAsync(task);

        foreach (var (targetStatus, movedAtUtc) in new[] { (TaskItemStatus.InProgress, Now.AddHours(1)), (TaskItemStatus.Done, Now.AddHours(2)) })
        {
            await using var updateContext = _database.CreateFreshDbContext();
            var taskRepository            = new TaskRepository(updateContext);
            var trackedTask               = await taskRepository.GetByIdAsync(task.Id);
            trackedTask!.ChangeStatus(targetStatus, movedAtUtc);
            await new UnitOfWork(updateContext).SaveChangesAsync();
        }

        await using var readContext = _database.CreateFreshDbContext();
        var statusChanges = await readContext.TaskStatusChanges
            .Where(statusChange => statusChange.TaskId == task.Id)
            .OrderBy(statusChange => statusChange.ChangedAtUtc)
            .ToListAsync();
        statusChanges.Select(statusChange => (statusChange.FromStatus, statusChange.ToStatus, statusChange.ChangedAtUtc, statusChange.ChangedBy, statusChange.IsCurrent))
            .Should().Equal(
                (null, TaskItemStatus.Todo, Now, user.Id, false),
                (TaskItemStatus.Todo, TaskItemStatus.InProgress, Now.AddHours(1), user.Id, false),
                (TaskItemStatus.InProgress, TaskItemStatus.Done, Now.AddHours(2), user.Id, true));
    }

    [Fact]
    public async Task Add_ForTaskAlreadyMovedThroughTheWorkflow_StoresItsHistory()
    {
        var user     = await _database.AddUserAsync();
        var doneTask = MovedThroughWorkflowTo(TaskItem.Create(user.Id, "done before saving", null, null, Now), TaskItemStatus.Done);

        await SaveTasksAsync(doneTask);

        await using var readContext = _database.CreateFreshDbContext();
        var storedHistory           = await readContext.TaskStatusChanges.Where(statusChange => statusChange.TaskId == doneTask.Id).ToListAsync();
        storedHistory.Should().HaveCount(3);
        storedHistory.Should().ContainSingle(statusChange => statusChange.IsCurrent).Which.ToStatus.Should().Be(TaskItemStatus.Done);
    }

    [Fact]
    public async Task DeletedTask_StaysInTheTableButIsHiddenFromEveryQuery()
    {
        var user     = await _database.AddUserAsync();
        var task     = TaskItem.Create(user.Id, "to delete", null, null, Now);
        var keptTask = TaskItem.Create(user.Id, "kept", null, null, Now);
        await SaveTasksAsync(task, keptTask);

        await using (var deleteContext = _database.CreateFreshDbContext())
        {
            var taskRepository = new TaskRepository(deleteContext);
            var trackedTask    = await taskRepository.GetByIdAsync(task.Id);
            trackedTask!.Delete(Now.AddHours(1));
            await new UnitOfWork(deleteContext).SaveChangesAsync();
        }

        await using var readContext = _database.CreateFreshDbContext();
        (await new TaskRepository(readContext).GetByIdAsync(task.Id)).Should().BeNull();
        var readRepository = new TaskReadRepository(readContext);
        (await readRepository.FindByIdAsync(task.Id)).Should().BeNull();
        (await readRepository.ListPageAsync(user.Id, new TaskListFilter(null, null), Today, 0, 10)).TotalCount.Should().Be(1);
        (await readRepository.CountByStatusAsync(user.Id, null, Today)).All.Should().Be(1);

        var deletedRow = await readContext.Tasks.IgnoreQueryFilters().SingleAsync(storedTask => storedTask.Id == task.Id);
        deletedRow.IsActive.Should().BeFalse();
        deletedRow.DeletedBy.Should().Be(user.Id);
        deletedRow.DeletedAtUtc.Should().Be(Now.AddHours(1));
    }

    [Fact]
    public async Task Add_ForUnknownUser_IsRejectedByForeignKeyOnSave()
    {
        await using var dbContext = _database.CreateFreshDbContext();
        new TaskRepository(dbContext).Add(TaskItem.Create(Guid.NewGuid(), "orphan", null, null, Now));
        var addOrphanTask = () => new UnitOfWork(dbContext).SaveChangesAsync();

        await addOrphanTask.Should().ThrowAsync<DbUpdateException>();
    }
}
