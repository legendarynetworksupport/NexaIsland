namespace NexaIsland.Core.Focus;

public sealed record FocusSessionRecord(DateTimeOffset CompletedAtUtc, long FocusDurationTicks);

public sealed record FocusDaySummary(DateOnly Date, int CompletedSessions, TimeSpan FocusDuration);
