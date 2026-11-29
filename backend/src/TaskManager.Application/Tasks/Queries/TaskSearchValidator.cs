using FluentValidation;

namespace TaskManager.Application.Tasks.Queries;

public abstract class TaskSearchValidator<TQuery> : AbstractValidator<TQuery>
    where TQuery : ITaskSearch
{
    protected TaskSearchValidator()
    {
        RuleFor(query => query.Search)
            .MaximumLength(TaskSearchText.MaxLength).WithMessage(TaskSearchText.IsTooLong);
    }
}
