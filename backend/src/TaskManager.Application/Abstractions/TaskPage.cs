using TaskManager.Domain.Entities;

namespace TaskManager.Application.Abstractions;

public sealed record TaskPage(IReadOnlyList<TaskItem> Items, int TotalCount);
