using FluentValidation.TestHelper;
using TaskManager.Application.Common;
using TaskManager.Application.Tasks.Commands.ChangeTaskStatus;
using TaskManager.Application.Tasks.Commands.CreateTask;
using TaskManager.Application.Tasks.Commands.UpdateTask;
using TaskManager.Application.Tasks.Queries;
using TaskManager.Application.Tasks.Queries.GetTaskSummary;
using TaskManager.Application.Tasks.Queries.ListTasks;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tests.Tasks;

public sealed class TaskValidatorsTests
{
    private static readonly Guid UserId                           = Guid.NewGuid();
    private static readonly Guid TaskId                           = Guid.NewGuid();
    private static readonly string TitleOneCharacterTooLong       = new('x', TaskItem.MaxTitleLength + 1);
    private static readonly string DescriptionOneCharacterTooLong = new('x', TaskItem.MaxDescriptionLength + 1);
    private static readonly string SearchTextOneCharacterTooLong  = new('x', TaskSearchText.MaxLength + 1);

    private readonly CreateTaskCommandValidator _createTaskValidator             = new();
    private readonly UpdateTaskCommandValidator _updateTaskValidator             = new();
    private readonly ChangeTaskStatusCommandValidator _changeTaskStatusValidator = new();
    private readonly ListTasksQueryValidator _listTasksValidator                 = new(new TaskListPagingOptions { MaxPageSize = 100 });
    private readonly GetTaskSummaryQueryValidator _taskSummaryValidator          = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateTask_WithoutATitle_IsRejected(string missingTitle)
    {
        var result = _createTaskValidator.TestValidate(new CreateTaskCommand(UserId, missingTitle, null, null));

        result.ShouldHaveValidationErrorFor(command => command.Title).WithErrorMessage("Title is required.");
    }

    [Fact]
    public void CreateTask_WithTitleOrDescriptionOverTheLimit_IsRejectedOnBothFields()
    {
        var command = new CreateTaskCommand(UserId, TitleOneCharacterTooLong, DescriptionOneCharacterTooLong, null);

        var result = _createTaskValidator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(createTask => createTask.Title);
        result.ShouldHaveValidationErrorFor(createTask => createTask.Description);
    }

    [Fact]
    public void CreateTask_WithATitleAndNoOptionalFields_IsAccepted()
    {
        var result = _createTaskValidator.TestValidate(new CreateTaskCommand(UserId, "Buy milk", null, null));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void UpdateTask_AppliesTheSameTitleAndDescriptionRulesAsCreateTask()
    {
        var command = new UpdateTaskCommand(UserId, TaskId, "", DescriptionOneCharacterTooLong, null);

        var result = _updateTaskValidator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(updateTask => updateTask.Title).WithErrorMessage("Title is required.");
        result.ShouldHaveValidationErrorFor(updateTask => updateTask.Description);
    }

    [Fact]
    public void ChangeTaskStatus_WithAStatusOutsideTheWorkflow_IsRejected()
    {
        const TaskItemStatus statusThatDoesNotExist = (TaskItemStatus)99;

        var result = _changeTaskStatusValidator.TestValidate(new ChangeTaskStatusCommand(UserId, TaskId, statusThatDoesNotExist));

        result.ShouldHaveValidationErrorFor(command => command.Status).WithErrorMessage("Status is invalid.");
    }

    [Theory]
    [InlineData(0, 10, nameof(ListTasksQuery.Page))]
    [InlineData(1, 0, nameof(ListTasksQuery.PageSize))]
    [InlineData(1, 101, nameof(ListTasksQuery.PageSize))]
    public void ListTasks_WithPageOrPageSizeOutOfRange_IsRejectedOnThatField(int page, int pageSize, string rejectedField)
    {
        var result = _listTasksValidator.TestValidate(new ListTasksQuery(UserId, page, pageSize));

        result.ShouldHaveValidationErrorFor(rejectedField);
    }

    [Theory]
    [InlineData(1, null)]
    [InlineData(3, 100)]
    public void ListTasks_WithPagingInRange_OrNoPageSize_IsAccepted(int page, int? pageSize)
    {
        var result = _listTasksValidator.TestValidate(new ListTasksQuery(UserId, page, pageSize));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ListTasksAndTaskSummary_WithSearchTextOverTheLimit_AreRejectedWithTheSameMessage()
    {
        var listResult    = _listTasksValidator.TestValidate(new ListTasksQuery(UserId, Search: SearchTextOneCharacterTooLong));
        var summaryResult = _taskSummaryValidator.TestValidate(new GetTaskSummaryQuery(UserId, Search: SearchTextOneCharacterTooLong));

        listResult.ShouldHaveValidationErrorFor(query => query.Search).WithErrorMessage("Search text cannot exceed 100 characters.");
        summaryResult.ShouldHaveValidationErrorFor(query => query.Search).WithErrorMessage("Search text cannot exceed 100 characters.");
    }

    [Fact]
    public void ListTasksAndTaskSummary_WithSearchTextAtTheLimit_AreAccepted()
    {
        var longestSearchText = new string('x', TaskSearchText.MaxLength);

        _listTasksValidator.TestValidate(new ListTasksQuery(UserId, Search: longestSearchText)).ShouldNotHaveAnyValidationErrors();
        _taskSummaryValidator.TestValidate(new GetTaskSummaryQuery(UserId, Search: longestSearchText)).ShouldNotHaveAnyValidationErrors();
    }
}
