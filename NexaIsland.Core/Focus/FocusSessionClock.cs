namespace NexaIsland.Core.Focus;

public enum FocusSessionTransition
{
    None,
    FocusCompleted,
    BreakCompleted,
    FocusAndBreakCompleted
}

/// <summary>
/// Pure Focus/Pomodoro clock logic. UI timers only schedule redraws; this clock
/// determines elapsed time from absolute UTC deadlines rather than counting ticks.
/// </summary>
public static class FocusSessionClock
{
    private static readonly TimeSpan MinimumDuration = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MaximumDuration = TimeSpan.FromHours(3);

    public static void Start(FocusSessionState state, DateTimeOffset nowUtc, TimeSpan focusDuration)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.EndsAtUtc.HasValue)
            return;

        var paused = TimeSpan.FromTicks(Math.Max(0, state.PausedRemainingTicks));
        if (paused > TimeSpan.Zero)
        {
            state.EndsAtUtc = nowUtc.Add(paused);
            state.PausedRemainingTicks = 0;
            if (state.PlannedDurationTicks <= 0)
                state.PlannedDurationTicks = paused.Ticks;
            return;
        }

        state.IsBreak = false;
        var normalizedDuration = NormalizeDuration(focusDuration);
        state.PlannedDurationTicks = normalizedDuration.Ticks;
        state.EndsAtUtc = nowUtc.Add(normalizedDuration);
    }

    public static void Pause(FocusSessionState state, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!state.EndsAtUtc.HasValue)
            return;

        var remaining = state.EndsAtUtc.Value - nowUtc;
        state.PausedRemainingTicks = Math.Max(0, remaining.Ticks);
        state.EndsAtUtc = null;
    }

    public static void Reset(FocusSessionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.EndsAtUtc = null;
        state.PausedRemainingTicks = 0;
        state.IsBreak = false;
        state.PlannedDurationTicks = 0;
    }

    public static FocusSessionRecord? GetCompletedSession(FocusSessionState state, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.IsBreak || !state.EndsAtUtc.HasValue || state.EndsAtUtc.Value > nowUtc)
            return null;

        if (state.PlannedDurationTicks < MinimumDuration.Ticks ||
            state.PlannedDurationTicks > MaximumDuration.Ticks)
            return null;

        return new FocusSessionRecord(state.EndsAtUtc.Value, state.PlannedDurationTicks);
    }

    /// <summary>
    /// Advances a session after a UI tick or application restart. If the app was
    /// closed for the whole break, the cycle is completed without starting a stale break.
    /// </summary>
    public static FocusSessionTransition Advance(
        FocusSessionState state,
        DateTimeOffset nowUtc,
        TimeSpan breakDuration)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!state.EndsAtUtc.HasValue || state.EndsAtUtc.Value > nowUtc)
            return FocusSessionTransition.None;

        if (state.IsBreak)
        {
            Reset(state);
            return FocusSessionTransition.BreakCompleted;
        }

        state.CompletedFocusSessions = state.CompletedFocusSessions == int.MaxValue
            ? int.MaxValue
            : state.CompletedFocusSessions + 1;

        var breakEndsAt = state.EndsAtUtc.Value.Add(NormalizeDuration(breakDuration));
        if (breakEndsAt > nowUtc)
        {
            state.IsBreak = true;
            state.EndsAtUtc = breakEndsAt;
            state.PausedRemainingTicks = 0;
            return FocusSessionTransition.FocusCompleted;
        }

        Reset(state);
        return FocusSessionTransition.FocusAndBreakCompleted;
    }

    public static TimeSpan GetRemaining(
        FocusSessionState state,
        DateTimeOffset nowUtc,
        TimeSpan defaultFocusDuration)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.EndsAtUtc.HasValue)
        {
            var remaining = state.EndsAtUtc.Value - nowUtc;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        if (state.PausedRemainingTicks > 0)
            return TimeSpan.FromTicks(state.PausedRemainingTicks);

        return NormalizeDuration(defaultFocusDuration);
    }

    private static TimeSpan NormalizeDuration(TimeSpan duration)
    {
        if (duration < MinimumDuration) return MinimumDuration;
        return duration > MaximumDuration ? MaximumDuration : duration;
    }
}
