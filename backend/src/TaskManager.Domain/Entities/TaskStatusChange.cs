namespace TaskManager.Domain.Entities;

public sealed class TaskStatusChange : BaseEntity
{
    public Guid TaskId { get; private set; }
    public TaskItemStatus? FromStatus { get; private set; }
    public TaskItemStatus ToStatus { get; private set; }
    public Guid ChangedBy { get; private set; }
    public DateTime ChangedAtUtc { get; private set; }
    public bool IsCurrent { get; private set; }

    private TaskStatusChange() { }

    internal static TaskStatusChange Record(Guid taskId, TaskItemStatus? fromStatus, TaskItemStatus toStatus, Guid changedBy, DateTime changedAtUtc)
        => new()
        {
            Id           = Guid.NewGuid(),
            TaskId       = taskId,
            FromStatus   = fromStatus,
            ToStatus     = toStatus,
            ChangedBy    = changedBy,
            ChangedAtUtc = changedAtUtc,
            IsCurrent    = true
        };

    internal void MarkAsSuperseded() => IsCurrent = false;
}
