namespace TaskManager.Application.Dtos;

public sealed record UpdateTaskRequest(string Title, string? Description, DateOnly? DueDate, DateOnly? StartDate = null);
