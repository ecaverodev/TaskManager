using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Exceptions;

public sealed class InvalidStatusTransitionException(TaskItemStatus fromStatus, TaskItemStatus toStatus)
    : DomainException($"A task can't move from {fromStatus} to {toStatus}.")
{
    public TaskItemStatus FromStatus { get; } = fromStatus;
    public TaskItemStatus ToStatus { get; }   = toStatus;

    public override string ErrorCode => "invalid_status_transition";
}
