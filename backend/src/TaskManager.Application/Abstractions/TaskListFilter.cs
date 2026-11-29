using TaskManager.Domain.Entities;

namespace TaskManager.Application.Abstractions;

public sealed record TaskListFilter(TaskItemStatus? Status = null, TaskFocus? Focus = null, string? SearchText = null);
