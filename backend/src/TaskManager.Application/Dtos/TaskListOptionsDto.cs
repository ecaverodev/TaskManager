using TaskManager.Application.Abstractions;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Dtos;

public sealed record TaskListOptionsDto(
    IReadOnlyList<int> PageSizes,
    int DefaultPageSize,
    int MaxPageSize,
    IReadOnlyList<TaskItemStatus> Statuses,
    IReadOnlyList<TaskFocus> Focuses);
