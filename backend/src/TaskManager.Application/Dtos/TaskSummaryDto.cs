namespace TaskManager.Application.Dtos;

public sealed record TaskSummaryDto(int All, int Todo, int InProgress, int Done, int Overdue);
