using FluentValidation;
using TaskManager.Application.Behaviors;
using TaskManager.Application.Dtos;
using TaskManager.Application.Tasks.Commands.CreateTask;
using TaskManager.Domain.Entities;
using RequestValidationException = TaskManager.Application.Common.ValidationException;

namespace TaskManager.Application.Tests.Behaviors;

public sealed class ValidationBehaviorTests
{
    private static readonly TaskDto TaskReturnedByTheHandler = new(
        Guid.NewGuid(), "Buy milk", null, TaskItemStatus.Todo, default, null, false, [], default, default);

    private bool _handlerWasCalled;

    private Task<TaskDto> Handler()
    {
        _handlerWasCalled = true;
        return Task.FromResult(TaskReturnedByTheHandler);
    }

    private Task<TaskDto> SendThroughValidation(CreateTaskCommand command, params IValidator<CreateTaskCommand>[] validators)
        => new ValidationBehavior<CreateTaskCommand, TaskDto>(validators).Handle(command, Handler, CancellationToken.None);

    [Fact]
    public async Task InvalidRequest_ThrowsWithErrorsGroupedByFieldInClientCasing_AndNeverReachesTheHandler()
    {
        var commandWithoutTitle = new CreateTaskCommand(Guid.NewGuid(), "", new string('x', TaskItem.MaxDescriptionLength + 1), null);

        var send = () => SendThroughValidation(commandWithoutTitle, new CreateTaskCommandValidator());

        var thrown = await send.Should().ThrowAsync<RequestValidationException>();
        thrown.Which.Errors.Keys.Should().BeEquivalentTo("title", "description");
        thrown.Which.Errors["title"].Should().Equal("Title is required.");
        _handlerWasCalled.Should().BeFalse();
    }

    [Fact]
    public async Task ValidRequest_ReachesTheHandlerAndReturnsItsResponse()
    {
        var validCommand = new CreateTaskCommand(Guid.NewGuid(), "Buy milk", null, null);

        var response = await SendThroughValidation(validCommand, new CreateTaskCommandValidator());

        response.Should().Be(TaskReturnedByTheHandler);
        _handlerWasCalled.Should().BeTrue();
    }

    [Fact]
    public async Task RequestWithoutAnyValidator_ReachesTheHandler()
    {
        var commandWithoutTitle = new CreateTaskCommand(Guid.NewGuid(), "", null, null);

        await SendThroughValidation(commandWithoutTitle);

        _handlerWasCalled.Should().BeTrue();
    }
}
