namespace NexaIsland.Core.Focus;

/// <summary>
/// Keeps a bounded local history of completed focus sessions and builds
/// local-calendar summaries without depending on WPF or Windows APIs.
/// </summary>
public static class FocusStatisticsService
{
    private const int RetentionDays = 365;
    private const int MaximumRecords = 1000;
    private static readonly TimeSpan MinimumDuration = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MaximumDuration = TimeSpan.FromHours(3);

    public static List<FocusSessionRecord> Normalize(
        IEnumerable<FocusSessionRecord>? sessions,
        DateTimeOffset nowUtc)
    {
        if (sessions is null) return [];

        var oldest = nowUtc.AddDays(-RetentionDays);
        return sessions
            .Where(session => session is not null &&
                session.CompletedAtUtc >= oldest &&
                session.CompletedAtUtc <= nowUtc &&
                session.FocusDurationTicks >= MinimumDuration.Ticks &&
                session.FocusDurationTicks <= MaximumDuration.Ticks)
            .OrderBy(session => session.CompletedAtUtc)
            .TakeLast(MaximumRecords)
            .ToList();
    }

    public static List<FocusSessionRecord> AddCompletedSession(
        IEnumerable<FocusSessionRecord>? sessions,
        FocusSessionRecord completedSession,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(completedSession);
        var updated = sessions is null
            ? new[] { completedSession }
            : sessions.Append(completedSession);
        return Normalize(updated, nowUtc);
    }

    public static IReadOnlyList<FocusDaySummary> GetLastSevenDays(
        IEnumerable<FocusSessionRecord>? sessions,
        DateTimeOffset nowUtc,
        TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nowUtc, timeZone).DateTime);
        var summaries = Normalize(sessions, nowUtc)
            .GroupBy(session => DateOnly.FromDateTime(
                TimeZoneInfo.ConvertTime(session.CompletedAtUtc, timeZone).DateTime))
            .ToDictionary(
                group => group.Key,
                group => new FocusDaySummary(
                    group.Key,
                    group.Count(),
                    TimeSpan.FromTicks(group.Sum(session => session.FocusDurationTicks))));

        return Enumerable.Range(0, 7)
            .Select(offset =>
            {
                var date = today.AddDays(offset - 6);
                return summaries.TryGetValue(date, out var summary)
                    ? summary
                    : new FocusDaySummary(date, 0, TimeSpan.Zero);
            })
            .ToArray();
    }
}
