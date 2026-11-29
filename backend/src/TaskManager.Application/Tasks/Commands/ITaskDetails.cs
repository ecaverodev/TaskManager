namespace TaskManager.Application.Tasks.Commands;

public interface ITaskDetails
{
    string Title { get; }
    string? Description { get; }
}
