using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Persistence;

internal sealed class DemoTaskHistoryGenerator(Guid userId, DateOnly today, DateTime nowUtc)
{
    private const int RandomSeedForReproducibleDemoData = 2026;
    private const int DaysOfCompletedHistory            = 365;
    private const int CompletedHistorySize              = 300;
    private const int OverdueBacklogSize                = 6;
    private const int UpcomingTaskCount                 = 22;

    private static readonly string[] TitleTemplates =
    [
        "Review pull request #{number}",
        "Fix bug in {area}",
        "Refactor {area} module",
        "Write tests for {area}",
        "Update dependencies",
        "Weekly 1:1 with {person}",
        "Prepare sprint review",
        "Plan next sprint",
        "Write release notes v{version}",
        "Deploy v{version} to staging",
        "Investigate slow query in {area}",
        "Pair programming with {person}",
        "Document {area} API",
        "Reply to {person} about {area}",
        "Code review for {person}",
        "Clean up feature flags",
        "Rotate API keys",
        "Backlog grooming",
        "Pay electricity bill",
        "Book dentist appointment",
        "Renew gym membership",
        "Read chapter on {area}",
        "Update CV and LinkedIn",
        "Run retrospective",
    ];

    private static readonly string[] ProductAreas =
        ["authentication", "payments", "search", "notifications", "reporting", "checkout", "user profile", "the dashboard", "the mobile layout", "caching"];

    private static readonly string[] Colleagues = ["Ana", "Luis", "Marta", "Carlos", "Sofia", "Diego", "Valeria", "Jorge"];

    private static readonly string[] Descriptions =
    [
        "Follow up in the team channel when done.",
        "Check the acceptance criteria in the ticket first.",
        "Keep it small: one pull request.",
        "Ask for a second review before merging.",
        "Timebox to two hours.",
        "Add notes to the wiki afterwards.",
    ];

    private readonly Random _random = new(RandomSeedForReproducibleDemoData);

    public IEnumerable<TaskItem> Generate()
        => GenerateCompletedHistory()
            .Concat(GenerateOverdueBacklog())
            .Concat(GenerateUpcomingWork());

    private IEnumerable<TaskItem> GenerateCompletedHistory()
    {
        for (var taskNumber = 0; taskNumber < CompletedHistorySize; taskNumber++)
        {
            var daysAgo                  = _random.Next(1, DaysOfCompletedHistory + 1);
            var dueDate                  = today.AddDays(-daysAgo);
            var daysCreatedBeforeDueDate = _random.Next(1, 15);
            var createdAtUtc             = nowUtc.AddDays(-daysAgo - daysCreatedBeforeDueDate);
            var task                     = TaskItem.Create(userId, RandomTitle(), RandomDescription(), dueDate, createdAtUtc);

            var startedAtUtc             = createdAtUtc;
            var daysFinishedAfterDueDate = _random.Next(0, 3);
            task.ChangeStatus(TaskItemStatus.InProgress, startedAtUtc);
            task.ChangeStatus(TaskItemStatus.Done, nowUtc.AddDays(-daysAgo + daysFinishedAfterDueDate));
            yield return task;
        }
    }

    private IEnumerable<TaskItem> GenerateOverdueBacklog()
    {
        for (var taskNumber = 0; taskNumber < OverdueBacklogSize; taskNumber++)
        {
            var dueDate          = today.AddDays(-_random.Next(1, 5));
            var task             = TaskItem.Create(userId, RandomTitle(), RandomDescription(), dueDate, nowUtc.AddDays(-10));
            var isEveryThirdTask = taskNumber % 3 == 0;
            if (isEveryThirdTask)
                task.ChangeStatus(TaskItemStatus.InProgress, nowUtc.AddDays(-2));
            yield return task;
        }
    }

    private IEnumerable<TaskItem> GenerateUpcomingWork()
    {
        const int firstUpcomingDayAfterNamedTasks = 4;
        const int lastUpcomingDayExclusive        = 43;
        for (var taskNumber = 0; taskNumber < UpcomingTaskCount; taskNumber++)
        {
            var isEverySixthTask = taskNumber % 6 == 5;
            DateOnly? dueDate = isEverySixthTask
                ? null
                : today.AddDays(_random.Next(firstUpcomingDayAfterNamedTasks, lastUpcomingDayExclusive));
            var task              = TaskItem.Create(userId, RandomTitle(), RandomDescription(), dueDate, nowUtc.AddDays(-_random.Next(0, 6)));
            var isEveryFourthTask = taskNumber % 4 == 0;
            if (isEveryFourthTask)
                task.ChangeStatus(TaskItemStatus.InProgress, nowUtc);
            yield return task;
        }
    }

    private string PickRandom(string[] candidates) => candidates[_random.Next(candidates.Length)];

    private string RandomTitle() => PickRandom(TitleTemplates)
        .Replace("{area}", PickRandom(ProductAreas))
        .Replace("{person}", PickRandom(Colleagues))
        .Replace("{number}", _random.Next(100, 999).ToString())
        .Replace("{version}", $"1.{_random.Next(1, 30)}");

    private string? RandomDescription() => _random.Next(3) == 0 ? null : PickRandom(Descriptions);
}
