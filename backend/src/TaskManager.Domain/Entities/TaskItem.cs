using TaskManager.Domain.Exceptions;

namespace TaskManager.Domain.Entities;

public sealed class TaskItem : AuditableEntity
{
    public const int MaxTitleLength       = 120;
    public const int MaxDescriptionLength = 2000;

    private static readonly IReadOnlyDictionary<TaskItemStatus, TaskItemStatus[]> AllowedNextStatusesByStatus =
        new Dictionary<TaskItemStatus, TaskItemStatus[]>
        {
            [TaskItemStatus.Todo]       = [TaskItemStatus.InProgress],
            [TaskItemStatus.InProgress] = [TaskItemStatus.Done],
            [TaskItemStatus.Done]       = [TaskItemStatus.InProgress],
        };

    public Guid UserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public TaskItemStatus Status { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? DueDate { get; private set; }

    private readonly List<TaskStatusChange> _statusChanges = [];
    public IReadOnlyCollection<TaskStatusChange> StatusChanges => _statusChanges;

    private TaskItem() { }

    public static TaskItem Create(Guid userId, string title, string? description, DateOnly? dueDate, DateTime nowUtc, DateOnly? startDate = null)
    {
        if (userId == Guid.Empty)
            throw new RequiredValueException(TaskItemErrors.OwnerIsRequired);

        var task = new TaskItem
        {
            Id     = Guid.NewGuid(),
            UserId = userId,
            Status = TaskItemStatus.Todo
        };
        task.MarkAsCreatedBy(userId, nowUtc);
        var startsOnCreationDay = DateOnly.FromDateTime(nowUtc);
        task.SetDetails(title, description, startDate ?? startsOnCreationDay, dueDate, nowUtc, isNewTask: true);
        task.RecordStatus(fromStatus: null, toStatus: TaskItemStatus.Todo, nowUtc);
        return task;
    }

    public void Update(string title, string? description, DateOnly? dueDate, DateTime nowUtc, DateOnly? startDate = null)
        => SetDetails(title, description, startDate ?? StartDate, dueDate, nowUtc, isNewTask: false);

    public IReadOnlyList<TaskItemStatus> AllowedTransitions => AllowedNextStatusesByStatus[Status];

    public void ChangeStatus(TaskItemStatus targetStatus, DateTime nowUtc)
    {
        if (!Enum.IsDefined(targetStatus))
            throw new InvalidStatusException(TaskItemErrors.StatusIsInvalid);
        if (!AllowedTransitions.Contains(targetStatus))
            throw new InvalidStatusTransitionException(Status, targetStatus);

        RecordStatus(fromStatus: Status, toStatus: targetStatus, nowUtc);
        Status = targetStatus;
        MarkAsUpdatedBy(UserId, nowUtc);
    }

    public void Delete(DateTime nowUtc)
    {
        if (!IsActive)
            throw new EntityAlreadyDeletedException(TaskItemErrors.AlreadyDeleted);

        MarkAsDeletedBy(UserId, nowUtc);
    }

    public bool IsOwnedBy(Guid userId) => UserId == userId;

    public bool IsOverdue(DateOnly today) => Status != TaskItemStatus.Done && DueDate is { } dueDate && dueDate < today;

    private void SetDetails(string title, string? description, DateOnly startDate, DateOnly? dueDate, DateTime nowUtc, bool isNewTask)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new RequiredValueException(TaskItemErrors.TitleIsRequired);
        if (title.Trim().Length > MaxTitleLength)
            throw new ValueTooLongException(TaskItemErrors.TitleIsTooLong);
        if (description is not null && description.Length > MaxDescriptionLength)
            throw new ValueTooLongException(TaskItemErrors.DescriptionIsTooLong);

        var isDueDateBeingSet = isNewTask || dueDate != DueDate;
        if (isDueDateBeingSet)
            RejectDueDateInThePast(dueDate, today: DateOnly.FromDateTime(nowUtc));

        if (dueDate is { } newDueDate && startDate > newDueDate)
            throw new InvalidDateRangeException(TaskItemErrors.StartDateIsAfterDueDate);

        Title       = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        StartDate   = startDate;
        DueDate     = dueDate;
        MarkAsUpdatedBy(UserId, nowUtc);
    }

    private void RecordStatus(TaskItemStatus? fromStatus, TaskItemStatus toStatus, DateTime nowUtc)
    {
        foreach (var supersededChange in _statusChanges.Where(statusChange => statusChange.IsCurrent))
            supersededChange.MarkAsSuperseded();

        _statusChanges.Add(TaskStatusChange.Record(Id, fromStatus, toStatus, changedBy: UserId, nowUtc));
    }

    private static void RejectDueDateInThePast(DateOnly? dueDate, DateOnly today)
    {
        if (dueDate is { } newDueDate && newDueDate < today)
            throw new DateInThePastException(TaskItemErrors.DueDateIsInThePast);
    }
}
