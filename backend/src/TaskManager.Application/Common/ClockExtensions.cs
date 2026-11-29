namespace TaskManager.Application.Common;

internal static class ClockExtensions
{
    public static DateTime UtcNow(this TimeProvider timeProvider) => timeProvider.GetUtcNow().UtcDateTime;

    public static DateOnly UtcToday(this TimeProvider timeProvider) => DateOnly.FromDateTime(timeProvider.UtcNow());
}
