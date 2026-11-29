using FluentValidation;
using TaskManager.Application.Common;

namespace TaskManager.Application.Tasks.Queries.ListTasks;

public sealed class ListTasksQueryValidator : TaskSearchValidator<ListTasksQuery>
{
    private const int FirstPage   = 1;
    private const int MinPageSize = 1;

    public ListTasksQueryValidator(TaskListPagingOptions pagingOptions)
    {
        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(FirstPage).WithMessage("Page must be 1 or greater.");

        RuleFor(query => query.PageSize)
            .InclusiveBetween(MinPageSize, pagingOptions.MaxPageSize)
            .WithMessage($"Page size must be between {MinPageSize} and {pagingOptions.MaxPageSize}.");
    }
}
