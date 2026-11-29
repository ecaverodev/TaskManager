namespace TaskManager.Application.Tasks.Queries;

public static class TaskSearchText
{
    public const int MaxLength = 100;
    public static readonly string IsTooLong = $"Search text cannot exceed {MaxLength} characters.";

    public static string? TrimmedOrNullWhenBlank(string? typedText)
        => string.IsNullOrWhiteSpace(typedText) ? null : typedText.Trim();
}
