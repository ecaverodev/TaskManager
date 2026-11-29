using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Filters;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Dtos;
using TaskManager.Application.Tasks.Commands.ChangeTaskStatus;
using TaskManager.Application.Tasks.Commands.CreateTask;
using TaskManager.Application.Tasks.Commands.DeleteTask;
using TaskManager.Application.Tasks.Commands.UpdateTask;
using TaskManager.Application.Tasks.Queries.GetTask;
using TaskManager.Application.Tasks.Queries.GetTaskListOptions;
using TaskManager.Application.Tasks.Queries.GetTaskSummary;
using TaskManager.Application.Tasks.Queries.ListTasks;
using TaskManager.Domain.Entities;

namespace TaskManager.Api.Controllers;

[Authorize]
[Route("api/tasks")]
public sealed class TasksController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet]
    [ProducesResponseType<PagedResult<TaskDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<TaskDto>>> List(
        [FromQuery] TaskItemStatus? status,
        [FromQuery] TaskFocus? focus,
        [FromQuery] string? search,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int? pageSize = null)
        => Ok(await Sender.Send(new ListTasksQuery(CurrentUserId, page, pageSize, status, focus, search), cancellationToken));

    [HttpGet("options")]
    [ProducesResponseType<TaskListOptionsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskListOptionsDto>> GetListOptions(CancellationToken cancellationToken)
        => Ok(await Sender.Send(new GetTaskListOptionsQuery(), cancellationToken));

    [HttpGet("summary")]
    [ProducesResponseType<TaskSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskSummaryDto>> GetSummary(
        [FromQuery] TaskFocus? focus,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
        => Ok(await Sender.Send(new GetTaskSummaryQuery(CurrentUserId, focus, search), cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TaskDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await Sender.Send(new GetTaskQuery(CurrentUserId, id), cancellationToken));

    [HttpPost]
    [SuccessMessage(SuccessMessages.TaskCreated)]
    [ProducesResponseType<TaskDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskDto>> Create(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var createTask  = new CreateTaskCommand(CurrentUserId, request.Title, request.Description, request.DueDate, request.StartDate);
        var createdTask = await Sender.Send(createTask, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = createdTask.Id }, createdTask);
    }

    [HttpPut("{id:guid}")]
    [SuccessMessage(SuccessMessages.TaskUpdated)]
    [ProducesResponseType<TaskDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> Update(Guid id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var updateTask = new UpdateTaskCommand(CurrentUserId, id, request.Title, request.Description, request.DueDate, request.StartDate);
        return Ok(await Sender.Send(updateTask, cancellationToken));
    }

    [HttpPost("{id:guid}/status")]
    [SuccessMessage]
    [ProducesResponseType<TaskDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> ChangeStatus(Guid id, ChangeTaskStatusRequest request, CancellationToken cancellationToken)
    {
        var statusChange = await Sender.Send(new ChangeTaskStatusCommand(CurrentUserId, id, request.Status), cancellationToken);
        SuccessMessageAttribute.UseMessageForThisRequest(
            HttpContext, StatusChangeMessageKey(statusChange.PreviousStatus, statusChange.Task.Status));
        return Ok(statusChange.Task);
    }

    [HttpDelete("{id:guid}")]
    [SuccessMessage(SuccessMessages.TaskDeleted)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await Sender.Send(new DeleteTaskCommand(CurrentUserId, id), cancellationToken);
        return NoContent();
    }

    private static string StatusChangeMessageKey(TaskItemStatus previousStatus, TaskItemStatus newStatus)
        => (previousStatus, newStatus) switch
        {
            (TaskItemStatus.Done, _) => SuccessMessages.TaskReopened,
            (_, TaskItemStatus.Done) => SuccessMessages.TaskMarkedDone,
            _                        => SuccessMessages.TaskStarted,
        };
}
