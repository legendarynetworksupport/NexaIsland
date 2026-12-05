using NexaIsland.Core.Models;

namespace NexaIsland.Core.Tasks;

public enum TaskListFilter
{
    All = 0,
    Open = 1,
    Done = 2
}

public readonly record struct TaskCompletionResult(bool Changed, IslandTask? NextOccurrence);

/// <summary>
/// Owns the platform-independent task collection rules used by the persisted application state.
/// </summary>
public static class TaskCollectionService
{
    public static List<IslandTask> Normalize(IEnumerable<IslandTask?>? tasks)
    {
        if (tasks is null)
            return [];

        var normalized = tasks
            .Where(task => task is not null && !string.IsNullOrWhiteSpace(task.Title))
            .Select(task => task!)
            .ToList();

        foreach (var task in normalized)
        {
            if (!Enum.IsDefined(task.Recurrence))
                task.Recurrence = TaskRecurrence.None;

            if (!task.DueAt.HasValue)
            {
                task.Recurrence = TaskRecurrence.None;
                task.RecurrenceDayOfMonth = 0;
            }
            else if (task.Recurrence == TaskRecurrence.Monthly)
            {
                if (task.RecurrenceDayOfMonth is < 1 or > 31)
                    task.RecurrenceDayOfMonth = task.DueAt.Value.Day;
            }
            else
            {
                task.RecurrenceDayOfMonth = 0;
            }
        }

        return normalized;
    }

    /// <summary>
    /// Adds or updates a task. A monthly task keeps its original day anchor when its due date is unchanged.
    /// Returns false for blank titles, missing due dates on recurring tasks, or an unknown edit ID.
    /// </summary>
    public static bool TrySave(
        IList<IslandTask> tasks,
        Guid? editingId,
        string? title,
        DateTime? dueAt,
        TaskRecurrence recurrence,
        out IslandTask? savedTask)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        savedTask = null;

        var normalizedTitle = title?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedTitle))
            return false;

        if (!Enum.IsDefined(recurrence))
            recurrence = TaskRecurrence.None;

        if (recurrence != TaskRecurrence.None && !dueAt.HasValue)
            return false;

        var existing = editingId.HasValue
            ? tasks.FirstOrDefault(task => task.Id == editingId.Value)
            : null;

        if (editingId.HasValue && existing is null)
            return false;

        var recurrenceDayOfMonth = recurrence == TaskRecurrence.Monthly
            ? existing is { Recurrence: TaskRecurrence.Monthly } &&
              existing.DueAt?.Date == dueAt?.Date &&
              existing.RecurrenceDayOfMonth is >= 1 and <= 31
                ? existing.RecurrenceDayOfMonth
                : dueAt!.Value.Day
            : 0;

        if (existing is not null)
        {
            existing.Title = normalizedTitle;
            existing.DueAt = dueAt;
            existing.ReminderShown = false;
            existing.Recurrence = recurrence;
            existing.RecurrenceDayOfMonth = recurrenceDayOfMonth;
            savedTask = existing;
            return true;
        }

        savedTask = new IslandTask
        {
            Title = normalizedTitle,
            DueAt = dueAt,
            Recurrence = recurrence,
            RecurrenceDayOfMonth = recurrenceDayOfMonth
        };
        tasks.Insert(0, savedTask);
        return true;
    }

    public static IReadOnlyList<IslandTask> Filter(
        IEnumerable<IslandTask> tasks,
        TaskListFilter filter)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        return filter switch
        {
            TaskListFilter.Open => tasks.Where(task => !task.IsDone).ToArray(),
            TaskListFilter.Done => tasks.Where(task => task.IsDone).ToArray(),
            _ => tasks.ToArray()
        };
    }

    public static TaskCompletionResult SetCompleted(
        IList<IslandTask> tasks,
        Guid taskId,
        bool isDone,
        DateTime completedAt)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        var task = tasks.FirstOrDefault(item => item.Id == taskId);
        if (task is null || task.IsDone == isDone)
            return default;

        task.IsDone = isDone;
        if (!isDone)
            return new TaskCompletionResult(true, null);

        var nextDue = TaskRecurrenceScheduler.GetNextDue(
            task.DueAt, task.Recurrence, completedAt, task.RecurrenceDayOfMonth);
        if (!nextDue.HasValue)
            return new TaskCompletionResult(true, null);

        var nextOccurrence = new IslandTask
        {
            Title = task.Title,
            DueAt = nextDue,
            Recurrence = task.Recurrence,
            RecurrenceDayOfMonth = task.RecurrenceDayOfMonth
        };
        tasks.Insert(0, nextOccurrence);
        return new TaskCompletionResult(true, nextOccurrence);
    }

    public static bool Remove(IList<IslandTask> tasks, Guid taskId)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        var index = -1;
        for (var i = 0; i < tasks.Count; i++)
        {
            if (tasks[i].Id == taskId)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
            return false;

        tasks.RemoveAt(index);
        return true;
    }

    public static DateTime? GetNextReminderAt(IEnumerable<IslandTask> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        var dueDates = tasks
            .Where(task => !task.IsDone && !task.ReminderShown && task.DueAt.HasValue)
            .Select(task => task.DueAt!.Value)
            .ToArray();
        return dueDates.Length > 0 ? dueDates.Min() : null;
    }

    public static IReadOnlyList<IslandTask> MarkDueRemindersShown(
        IList<IslandTask> tasks,
        DateTime now)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        var dueTasks = tasks
            .Where(task => !task.IsDone && !task.ReminderShown &&
                task.DueAt.HasValue && task.DueAt.Value <= now)
            .ToArray();

        foreach (var task in dueTasks)
            task.ReminderShown = true;

        return dueTasks;
    }
}
