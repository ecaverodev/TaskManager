namespace TaskManager.Application.Abstractions;

public sealed record TaskStatusCounts(int Todo, int InProgress, int Done, int Overdue)
{
    public int All => Todo + InProgress + Done;
}
