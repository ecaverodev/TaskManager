using TaskManager.Domain.Entities;

namespace TaskManager.Application.Dtos;

public sealed record TaskDto(
    Guid Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateOnly StartDate,
    DateOnly? DueDate,
    bool IsOverdue,
    IReadOnlyList<TaskItemStatus> AllowedTransitions,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
