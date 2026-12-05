namespace NexaIsland.Core.Tasks;

public enum TaskRecurrence
{
    None = 0,
    Daily = 1,
    Weekly = 2,
    Monthly = 3
}

/// <summary>
/// Calculates the next occurrence after a recurring task is completed.
/// Missed occurrences are skipped and monthly recurrence retains its anchor day.
/// </summary>
public static class TaskRecurrenceScheduler
{
    public static DateTime? GetNextDue(
        DateTime? dueAt,
        TaskRecurrence recurrence,
        DateTime completedAt,
        int monthDay = 0)
    {
        if (!dueAt.HasValue || recurrence == TaskRecurrence.None || !Enum.IsDefined(recurrence))
            return null;

        var due = dueAt.Value;
        if (due > completedAt)
            return due;

        var anchorDay = monthDay is >= 1 and <= 31 ? monthDay : due.Day;

        try
        {
            if (recurrence is TaskRecurrence.Daily or TaskRecurrence.Weekly)
            {
                var daysPerOccurrence = recurrence == TaskRecurrence.Daily ? 1 : 7;
                var elapsedDays = Math.Max(0, (completedAt.Date - due.Date).Days);
                var occurrences = Math.Max(1, elapsedDays / daysPerOccurrence);
                var next = due.AddDays(occurrences * daysPerOccurrence);

                while (next <= completedAt)
                    next = next.AddDays(daysPerOccurrence);

                return next;
            }

            if (recurrence == TaskRecurrence.Monthly)
            {
                var elapsedMonths = (completedAt.Year - due.Year) * 12 + completedAt.Month - due.Month;
                var occurrences = Math.Max(1, elapsedMonths);
                var next = AddMonthsAtAnchor(due, occurrences, anchorDay);

                while (next <= completedAt)
                {
                    occurrences++;
                    next = AddMonthsAtAnchor(due, occurrences, anchorDay);
                }

                return next;
            }
        }
        catch (ArgumentOutOfRangeException)
        {
            // A date near DateTime.MaxValue cannot produce another occurrence.
        }

        return null;
    }

    private static DateTime AddMonthsAtAnchor(DateTime due, int months, int anchorDay)
    {
        var absoluteMonth = (due.Year - 1) * 12 + due.Month - 1 + months;
        var year = absoluteMonth / 12 + 1;
        var month = absoluteMonth % 12 + 1;
        if (year > 9999)
            throw new ArgumentOutOfRangeException(nameof(months));

        var day = Math.Min(anchorDay, DateTime.DaysInMonth(year, month));
        return new DateTime(year, month, day, 0, 0, 0, due.Kind).Add(due.TimeOfDay);
    }
}
