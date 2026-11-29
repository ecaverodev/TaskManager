namespace TaskManager.Application.Tests;

public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public static readonly DateTimeOffset DefaultNow = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    public FixedTimeProvider() : this(DefaultNow) { }

    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
