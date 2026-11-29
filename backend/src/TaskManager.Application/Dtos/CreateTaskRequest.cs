namespace TaskManager.Application.Dtos;

public sealed record CreateTaskRequest(string Title, string? Description, DateOnly? DueDate, DateOnly? StartDate = null);
