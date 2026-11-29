using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Abstractions;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Persistence;

namespace TaskManager.Infrastructure.Repositories;

public sealed class TaskReadRepository(TaskManagerDbContext dbContext) : ITaskReadRepository
{
    public Task<TaskItem?> FindByIdAsync(Guid taskId, CancellationToken cancellationToken = default)
        => dbContext.Tasks.AsNoTracking().FirstOrDefaultAsync(task => task.Id == taskId, cancellationToken);

    public async Task<TaskPage> ListPageAsync(Guid userId, TaskListFilter filter, DateOnly today, int skip, int take, CancellationToken cancellationToken = default)
    {
        var matchingTasks = ContainingText(UserTasksInFocus(userId, filter.Focus, today), filter.SearchText);
        if (filter.Status is { } status)
            matchingTasks = matchingTasks.Where(task => task.Status == status);

        var totalCount = await matchingTasks.CountAsync(cancellationToken);

        var pageItems = await OrderOpenWorkByNearestDueDateThenHistoryByMostRecent(matchingTasks)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return new TaskPage(pageItems, totalCount);
    }

    public async Task<TaskStatusCounts> CountByStatusAsync(Guid userId, TaskFocus? focus, DateOnly today, string? searchText = null, CancellationToken cancellationToken = default)
    {
        var tasksInFocus = ContainingText(UserTasksInFocus(userId, focus, today), searchText);

        var countsByStatus = await tasksInFocus
            .GroupBy(task => task.Status)
            .Select(statusGroup => new { Status = statusGroup.Key, Count = statusGroup.Count() })
            .ToListAsync(cancellationToken);
        var overdueCount = await tasksInFocus.CountAsync(IsOverdueOn(today), cancellationToken);

        int CountWithStatus(TaskItemStatus status)
            => countsByStatus.FirstOrDefault(statusCount => statusCount.Status == status)?.Count ?? 0;

        return new TaskStatusCounts(
            CountWithStatus(TaskItemStatus.Todo),
            CountWithStatus(TaskItemStatus.InProgress),
            CountWithStatus(TaskItemStatus.Done),
            overdueCount);
    }

    private IQueryable<TaskItem> UserTasksInFocus(Guid userId, TaskFocus? focus, DateOnly today)
    {
        var userTasks = dbContext.Tasks.AsNoTracking().Where(task => task.UserId == userId);
        return focus switch
        {
            TaskFocus.Open       => userTasks.Where(task => task.Status != TaskItemStatus.Done),
            TaskFocus.Todo       => userTasks.Where(task => task.Status == TaskItemStatus.Todo),
            TaskFocus.InProgress => userTasks.Where(task => task.Status == TaskItemStatus.InProgress),
            TaskFocus.Done       => userTasks.Where(task => task.Status == TaskItemStatus.Done),
            TaskFocus.Overdue    => userTasks.Where(IsOverdueOn(today)),
            _                    => userTasks
        };
    }

    private static IQueryable<TaskItem> ContainingText(IQueryable<TaskItem> tasks, string? searchText)
    {
        if (searchText is null)
            return tasks;

        var containsSearchText = LikePattern.Containing(searchText);
        return tasks.Where(task =>
            EF.Functions.Like(task.Title, containsSearchText, LikePattern.EscapeCharacter)
            || (task.Description != null && EF.Functions.Like(task.Description, containsSearchText, LikePattern.EscapeCharacter)));
    }

    private static IQueryable<TaskItem> OrderOpenWorkByNearestDueDateThenHistoryByMostRecent(IQueryable<TaskItem> tasks)
        => tasks
            .OrderBy(task => task.Status == TaskItemStatus.Done)
            .ThenBy(task => task.Status != TaskItemStatus.Done && task.DueDate == null)
            .ThenBy(task => task.Status == TaskItemStatus.Done ? null : task.DueDate)
            .ThenByDescending(task => task.Status == TaskItemStatus.Done ? task.DueDate : null)
            .ThenByDescending(task => task.CreatedAtUtc)
            .ThenBy(task => task.Id);

    private static Expression<Func<TaskItem, bool>> IsOverdueOn(DateOnly today)
        => task => task.Status != TaskItemStatus.Done && task.DueDate != null && task.DueDate < today;
}
