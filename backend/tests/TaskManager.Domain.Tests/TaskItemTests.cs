using TaskManager.Domain.Entities;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Domain.Tests;

public class TaskItemTests
{
    private static readonly DateTime Now   = new(2026, 11, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);
    private static readonly Guid UserId    = Guid.NewGuid();

    [Fact]
    public void Create_WithValidData_SetsDefaultsAndTrimsInput()
    {
        var task = TaskItem.Create(UserId, "  Write tests  ", "  details  ", Today.AddDays(2), Now);

        task.Id.Should().NotBeEmpty();
        task.UserId.Should().Be(UserId);
        task.Title.Should().Be("Write tests");
        task.Description.Should().Be("details");
        task.Status.Should().Be(TaskItemStatus.Todo);
        task.DueDate.Should().Be(Today.AddDays(2));
        task.CreatedAtUtc.Should().Be(Now);
        task.UpdatedAtUtc.Should().Be(Now);
    }

    [Fact]
    public void Create_RecordsTheOwnerAsCreatorAndStartsActive()
    {
        var task = TaskItem.Create(UserId, "ok", null, null, Now);

        task.IsActive.Should().BeTrue();
        task.CreatedBy.Should().Be(UserId);
        task.UpdatedBy.Should().Be(UserId);
        task.DeletedBy.Should().BeNull();
        task.DeletedAtUtc.Should().BeNull();
    }

    [Fact]
    public void Create_RecordsTodoAsTheFirstAndCurrentStatus()
    {
        var task = TaskItem.Create(UserId, "ok", null, null, Now);

        var firstStatus = task.StatusChanges.Should().ContainSingle().Subject;
        firstStatus.TaskId.Should().Be(task.Id);
        firstStatus.FromStatus.Should().BeNull();
        firstStatus.ToStatus.Should().Be(TaskItemStatus.Todo);
        firstStatus.ChangedBy.Should().Be(UserId);
        firstStatus.ChangedAtUtc.Should().Be(Now);
        firstStatus.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public void ChangeStatus_RecordsEachMoveWithItsDateAndWhoMadeIt()
    {
        var task = TaskItem.Create(UserId, "ok", null, null, Now);

        task.ChangeStatus(TaskItemStatus.InProgress, Now.AddHours(1));
        task.ChangeStatus(TaskItemStatus.Done, Now.AddHours(2));

        task.StatusChanges.Select(statusChange => (statusChange.FromStatus, statusChange.ToStatus, statusChange.ChangedAtUtc, statusChange.ChangedBy))
            .Should().Equal(
                (null, TaskItemStatus.Todo, Now, UserId),
                (TaskItemStatus.Todo, TaskItemStatus.InProgress, Now.AddHours(1), UserId),
                (TaskItemStatus.InProgress, TaskItemStatus.Done, Now.AddHours(2), UserId));
    }

    [Fact]
    public void ChangeStatus_LeavesOnlyTheLatestMoveMarkedAsCurrent()
    {
        var task = TaskItem.Create(UserId, "ok", null, null, Now);

        task.ChangeStatus(TaskItemStatus.InProgress, Now.AddHours(1));
        task.ChangeStatus(TaskItemStatus.Done, Now.AddHours(2));

        task.StatusChanges.Select(statusChange => statusChange.IsCurrent).Should().Equal(false, false, true);
        task.StatusChanges.Single(statusChange => statusChange.IsCurrent).ToStatus.Should().Be(task.Status);
    }

    [Fact]
    public void ChangeStatus_WhenTheMoveIsNotAllowed_RecordsNothing()
    {
        var task = TaskItem.Create(UserId, "ok", null, null, Now);

        var skipToDone = () => task.ChangeStatus(TaskItemStatus.Done, Now);

        skipToDone.Should().ThrowExactly<InvalidStatusTransitionException>();
        task.StatusChanges.Should().ContainSingle().Which.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public void Delete_MarksTheTaskInactiveAndRecordsWhoAndWhen()
    {
        var task = TaskItem.Create(UserId, "ok", null, null, Now);

        task.Delete(Now.AddHours(4));

        task.IsActive.Should().BeFalse();
        task.DeletedBy.Should().Be(UserId);
        task.DeletedAtUtc.Should().Be(Now.AddHours(4));
    }

    [Fact]
    public void Delete_Twice_Throws()
    {
        var task = TaskItem.Create(UserId, "ok", null, null, Now);
        task.Delete(Now);

        var deleteAgain = () => task.Delete(Now.AddHours(1));

        deleteAgain.Should().ThrowExactly<EntityAlreadyDeletedException>().WithMessage("The task is already deleted.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankTitle_Throws(string blankTitle)
    {
        var createTask = () => TaskItem.Create(UserId, blankTitle, null, null, Now);
        createTask.Should().ThrowExactly<RequiredValueException>().WithMessage("Title is required.");
    }

    [Fact]
    public void Create_WithTooLongTitle_Throws()
    {
        var createTask = () => TaskItem.Create(UserId, new string('x', TaskItem.MaxTitleLength + 1), null, null, Now);
        createTask.Should().ThrowExactly<ValueTooLongException>().WithMessage("*cannot exceed*");
    }

    [Fact]
    public void Create_WithTooLongDescription_Throws()
    {
        var createTask = () => TaskItem.Create(UserId, "ok", new string('x', TaskItem.MaxDescriptionLength + 1), null, Now);
        createTask.Should().ThrowExactly<ValueTooLongException>();
    }

    [Fact]
    public void Create_WithoutUser_Throws()
    {
        var createTask = () => TaskItem.Create(Guid.Empty, "ok", null, null, Now);
        createTask.Should().ThrowExactly<RequiredValueException>().WithMessage("*belong to a user*");
    }

    [Fact]
    public void Create_WithPastDueDate_Throws()
    {
        var createTask = () => TaskItem.Create(UserId, "ok", null, Today.AddDays(-1), Now);
        createTask.Should().ThrowExactly<DateInThePastException>().WithMessage("Due date cannot be in the past.");
    }

    [Fact]
    public void Create_WithDueDateToday_IsAllowed()
    {
        var task = TaskItem.Create(UserId, "ok", null, Today, Now);
        task.DueDate.Should().Be(Today);
    }

    [Fact]
    public void Create_WithWhitespaceDescription_StoresNull()
    {
        TaskItem.Create(UserId, "ok", "   ", null, Now).Description.Should().BeNull();
    }

    [Fact]
    public void Update_ChangesFieldsAndTimestamp_ButNotTheStatus()
    {
        var task         = TaskItem.Create(UserId, "old", null, null, Now);
        var oneHourLater = Now.AddHours(1);

        task.Update("new", "desc", Today.AddDays(5), oneHourLater, startDate: Today.AddDays(1));

        task.Title.Should().Be("new");
        task.Description.Should().Be("desc");
        task.StartDate.Should().Be(Today.AddDays(1));
        task.DueDate.Should().Be(Today.AddDays(5));
        task.Status.Should().Be(TaskItemStatus.Todo);
        task.UpdatedAtUtc.Should().Be(oneHourLater);
        task.CreatedAtUtc.Should().Be(Now);
    }

    [Fact]
    public void Update_ChangingDueDateToPast_Throws()
    {
        var task       = TaskItem.Create(UserId, "ok", null, Today.AddDays(1), Now);
        var updateTask = () => task.Update("ok", null, Today.AddDays(-1), Now);
        updateTask.Should().ThrowExactly<DateInThePastException>();
    }

    [Fact]
    public void Create_WithoutStartDate_StartsToday()
    {
        TaskItem.Create(UserId, "ok", null, Today.AddDays(3), Now).StartDate.Should().Be(Today);
    }

    [Fact]
    public void Create_WithStartAfterDue_Throws()
    {
        var createTask = () => TaskItem.Create(UserId, "ok", null, Today.AddDays(2), Now, startDate: Today.AddDays(3));
        createTask.Should().ThrowExactly<InvalidDateRangeException>().WithMessage("Start date cannot be after the due date.");
    }

    [Fact]
    public void Create_WithStartEqualToDue_IsAllowed()
    {
        var task = TaskItem.Create(UserId, "ok", null, Today.AddDays(2), Now, startDate: Today.AddDays(2));
        task.StartDate.Should().Be(task.DueDate!.Value);
    }

    [Fact]
    public void Update_MovingStartAfterDue_Throws()
    {
        var task       = TaskItem.Create(UserId, "ok", null, Today.AddDays(2), Now);
        var updateTask = () => task.Update("ok", null, Today.AddDays(2), Now, startDate: Today.AddDays(5));
        updateTask.Should().ThrowExactly<InvalidDateRangeException>().WithMessage("Start date cannot be after the due date.");
    }

    [Fact]
    public void NewTask_CanOnlyBeStarted()
    {
        TaskItem.Create(UserId, "ok", null, null, Now).AllowedTransitions.Should().Equal(TaskItemStatus.InProgress);
    }

    [Fact]
    public void Workflow_TodoToInProgressToDone_ThenReopenBackToInProgress()
    {
        var task = TaskItem.Create(UserId, "ok", null, null, Now);

        task.ChangeStatus(TaskItemStatus.InProgress, Now.AddHours(1));
        task.AllowedTransitions.Should().Equal(TaskItemStatus.Done);

        task.ChangeStatus(TaskItemStatus.Done, Now.AddHours(2));
        task.AllowedTransitions.Should().Equal(TaskItemStatus.InProgress);
        task.UpdatedAtUtc.Should().Be(Now.AddHours(2));

        task.ChangeStatus(TaskItemStatus.InProgress, Now.AddHours(3));
        task.Status.Should().Be(TaskItemStatus.InProgress);
    }

    [Fact]
    public void ChangeStatus_FromDone_CannotGoBackToTodo()
    {
        var task = TaskItem.Create(UserId, "ok", null, null, Now);
        task.ChangeStatus(TaskItemStatus.InProgress, Now);
        task.ChangeStatus(TaskItemStatus.Done, Now);

        var moveToTodo = () => task.ChangeStatus(TaskItemStatus.Todo, Now);

        moveToTodo.Should().ThrowExactly<InvalidStatusTransitionException>().WithMessage("*can't move from Done to Todo*");
    }

    [Theory]
    [InlineData(TaskItemStatus.Done)]
    [InlineData(TaskItemStatus.Todo)]
    public void ChangeStatus_FromTodo_OnlyAllowsStart(TaskItemStatus statusOtherThanInProgress)
    {
        var task         = TaskItem.Create(UserId, "ok", null, null, Now);
        var changeStatus = () => task.ChangeStatus(statusOtherThanInProgress, Now);
        changeStatus.Should().ThrowExactly<InvalidStatusTransitionException>().WithMessage("*can't move from Todo to*");
    }

    [Fact]
    public void ChangeStatus_FromInProgress_CannotGoBackToTodo()
    {
        var task = TaskItem.Create(UserId, "ok", null, null, Now);
        task.ChangeStatus(TaskItemStatus.InProgress, Now);
        var moveToTodo = () => task.ChangeStatus(TaskItemStatus.Todo, Now);
        moveToTodo.Should().ThrowExactly<InvalidStatusTransitionException>();
    }

    [Fact]
    public void ChangeStatus_ToUndefinedStatus_Throws()
    {
        var task            = TaskItem.Create(UserId, "ok", null, null, Now);
        var undefinedStatus = (TaskItemStatus)99;
        var changeStatus    = () => task.ChangeStatus(undefinedStatus, Now);
        changeStatus.Should().ThrowExactly<InvalidStatusException>().WithMessage("Status is invalid.");
    }

    [Fact]
    public void OverdueTask_CanStillMoveThroughTheWorkflow()
    {
        var createdTenDaysAgo = Now.AddDays(-10);
        var dueFiveDaysAgo    = Today.AddDays(-5);
        var task              = TaskItem.Create(UserId, "late", null, dueFiveDaysAgo, createdTenDaysAgo);

        task.ChangeStatus(TaskItemStatus.InProgress, Now);
        task.ChangeStatus(TaskItemStatus.Done, Now);

        task.Status.Should().Be(TaskItemStatus.Done);
    }

    [Fact]
    public void IsOverdue_TrueOnlyWhenPastDueAndNotDone()
    {
        var task = TaskItem.Create(UserId, "ok", null, Today, Now);

        task.IsOverdue(Today).Should().BeFalse();
        task.IsOverdue(Today.AddDays(1)).Should().BeTrue();

        task.ChangeStatus(TaskItemStatus.InProgress, Now);
        task.ChangeStatus(TaskItemStatus.Done, Now);
        task.IsOverdue(Today.AddDays(1)).Should().BeFalse();
    }

    [Fact]
    public void IsOverdue_WithoutDueDate_IsFalse()
    {
        TaskItem.Create(UserId, "ok", null, null, Now).IsOverdue(Today.AddYears(1)).Should().BeFalse();
    }

    [Fact]
    public void IsOwnedBy_IsTrueOnlyForTheOwner()
    {
        var task = TaskItem.Create(UserId, "ok", null, null, Now);
        task.IsOwnedBy(UserId).Should().BeTrue();
        task.IsOwnedBy(Guid.NewGuid()).Should().BeFalse();
    }

    [Fact]
    public void ChangeStatus_IllegalMove_ThrowsAnExceptionThatCarriesBothStatusesAndAnErrorCode()
    {
        var task = TaskItem.Create(UserId, "Flow", null, null, Now);

        var skipToDone = () => task.ChangeStatus(TaskItemStatus.Done, Now);

        var illegalMove = skipToDone.Should().ThrowExactly<InvalidStatusTransitionException>().Which;
        illegalMove.FromStatus.Should().Be(TaskItemStatus.Todo);
        illegalMove.ToStatus.Should().Be(TaskItemStatus.Done);
        illegalMove.ErrorCode.Should().Be("invalid_status_transition");
        illegalMove.Should().BeAssignableTo<DomainException>();
    }
}
