using FluentValidation;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tasks.Commands;

public abstract class TaskDetailsValidator<TCommand> : AbstractValidator<TCommand>
    where TCommand : ITaskDetails
{
    protected TaskDetailsValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty().WithMessage(TaskItemErrors.TitleIsRequired)
            .MaximumLength(TaskItem.MaxTitleLength).WithMessage(TaskItemErrors.TitleIsTooLong);

        RuleFor(command => command.Description)
            .MaximumLength(TaskItem.MaxDescriptionLength).WithMessage(TaskItemErrors.DescriptionIsTooLong);
    }
}
