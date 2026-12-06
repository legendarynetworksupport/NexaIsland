namespace NexaIsland.Core.Water;

/// <summary>
/// Calculates local-time water reminders without requiring a polling timer.
/// Equal start/end values intentionally represent an all-day reminder window.
/// </summary>
public static class WaterReminderPolicy
{
    private const int MinimumIntervalMinutes = 15;
    private const int MaximumIntervalMinutes = 240;

    public static int NormalizeIntervalMinutes(int intervalMinutes) =>
        Math.Clamp(intervalMinutes, MinimumIntervalMinutes, MaximumIntervalMinutes);

    public static bool IsInsideWindow(DateTime localTime, TimeSpan start, TimeSpan end)
    {
        start = NormalizeTime(start);
        end = NormalizeTime(end);
        var time = localTime.TimeOfDay;

        if (start == end)
            return true;

        return start < end
            ? time >= start && time <= end
            : time >= start || time <= end;
    }

    public static bool IsReminderDue(
        DateTime now,
        DateTime? lastReminder,
        TimeSpan start,
        TimeSpan end,
        int intervalMinutes,
        int todayTotalMilliliters,
        int dailyGoalMilliliters,
        DateTime? lastWaterIntake = null)
    {
        if (dailyGoalMilliliters <= 0 ||
            todayTotalMilliliters >= dailyGoalMilliliters ||
            !IsInsideWindow(now, start, end))
        {
            return false;
        }

        var lastActivity = GetLatestActivity(lastReminder, lastWaterIntake);
        return !lastActivity.HasValue ||
            now - lastActivity.Value >= TimeSpan.FromMinutes(NormalizeIntervalMinutes(intervalMinutes));
    }

    /// <summary>
    /// Returns the next eligible local reminder time, or null once the daily goal is met.
    /// A reminder outside its configured window is deferred to the next window opening.
    /// </summary>
    public static DateTime? GetNextReminderAt(
        DateTime now,
        DateTime? lastReminder,
        TimeSpan start,
        TimeSpan end,
        int intervalMinutes,
        int todayTotalMilliliters,
        int dailyGoalMilliliters,
        DateTime? lastWaterIntake = null)
    {
        if (dailyGoalMilliliters <= 0 || todayTotalMilliliters >= dailyGoalMilliliters)
            return null;

        var interval = TimeSpan.FromMinutes(NormalizeIntervalMinutes(intervalMinutes));
        var lastActivity = GetLatestActivity(lastReminder, lastWaterIntake);
        var candidate = lastActivity?.Add(interval) ?? now;
        if (candidate < now)
            candidate = now;

        start = NormalizeTime(start);
        end = NormalizeTime(end);
        if (start == end)
            return candidate;

        var (windowStart, windowEnd) = GetWindowContainingOrFollowing(candidate, start, end);
        return candidate < windowStart ? windowStart : candidate <= windowEnd ? candidate : windowStart;
    }

    private static (DateTime Start, DateTime End) GetWindowContainingOrFollowing(
        DateTime candidate,
        TimeSpan start,
        TimeSpan end)
    {
        var date = candidate.Date;
        var time = candidate.TimeOfDay;

        if (start < end)
        {
            var startToday = date + start;
            var endToday = date + end;

            if (time < start)
                return (startToday, endToday);

            if (time > end)
                return (startToday.AddDays(1), endToday.AddDays(1));

            return (startToday, endToday);
        }

        var overnightStart = date + start;
        var overnightEnd = date.AddDays(1) + end;

        if (time <= end)
            return (overnightStart.AddDays(-1), date + end);

        return (overnightStart, overnightEnd);
    }

    private static DateTime? GetLatestActivity(DateTime? lastReminder, DateTime? lastWaterIntake)
    {
        if (!lastWaterIntake.HasValue || lastReminder >= lastWaterIntake)
            return lastReminder;

        return lastWaterIntake;
    }

    private static TimeSpan NormalizeTime(TimeSpan value) =>
        value >= TimeSpan.Zero && value < TimeSpan.FromDays(1)
            ? value
            : TimeSpan.Zero;
}
