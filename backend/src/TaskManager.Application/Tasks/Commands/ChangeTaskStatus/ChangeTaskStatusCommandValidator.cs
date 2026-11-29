using FluentValidation;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tasks.Commands.ChangeTaskStatus;

public sealed class ChangeTaskStatusCommandValidator : AbstractValidator<ChangeTaskStatusCommand>
{
    public ChangeTaskStatusCommandValidator()
    {
        RuleFor(command => command.Status).IsInEnum().WithMessage(TaskItemErrors.StatusIsInvalid);
    }
}
