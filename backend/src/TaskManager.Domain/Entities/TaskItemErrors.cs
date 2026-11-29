namespace TaskManager.Domain.Entities;

public static class TaskItemErrors
{
    public const string OwnerIsRequired         = "A task must belong to a user.";
    public const string TitleIsRequired         = "Title is required.";
    public const string StatusIsInvalid         = "Status is invalid.";
    public const string AlreadyDeleted          = "The task is already deleted.";
    public const string StartDateIsAfterDueDate = "Start date cannot be after the due date.";
    public const string DueDateIsInThePast      = "Due date cannot be in the past.";
    public static readonly string TitleIsTooLong = $"Title cannot exceed {TaskItem.MaxTitleLength} characters.";
    public static readonly string DescriptionIsTooLong = $"Description cannot exceed {TaskItem.MaxDescriptionLength} characters.";
}
