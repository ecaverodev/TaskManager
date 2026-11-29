namespace TaskManager.Application.Common;

public sealed class TaskListPagingOptions
{
    public const string SectionName = "TaskListPaging";

    public int[] PageSizes { get; set; }     = [];
    public int DefaultPageSize { get; set; } = 10;
    public int MaxPageSize { get; set; }     = 100;
}
