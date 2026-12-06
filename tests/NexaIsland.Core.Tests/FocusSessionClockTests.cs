using NexaIsland.Core.Focus;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class FocusSessionClockTests
{
    [Fact]
    public void StartCreatesAnAbsoluteUtcDeadline()
    {
        var now = new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero);
        var state = new FocusSessionState();

        FocusSessionClock.Start(state, now, TimeSpan.FromMinutes(25));

        Assert.Equal(now.AddMinutes(25), state.EndsAtUtc);
        Assert.Equal(TimeSpan.FromMinutes(25).Ticks, state.PlannedDurationTicks);
        Assert.False(state.IsBreak);
    }

    [Fact]
    public void PauseAndResumePreserveTheRemainingDuration()
    {
        var now = DateTimeOffset.UtcNow;
        var state = new FocusSessionState();
        FocusSessionClock.Start(state, now, TimeSpan.FromMinutes(25));

        FocusSessionClock.Pause(state, now.AddMinutes(7));

        Assert.Null(state.EndsAtUtc);
        Assert.Equal(TimeSpan.FromMinutes(18).Ticks, state.PausedRemainingTicks);

        FocusSessionClock.Start(state, now.AddMinutes(10), TimeSpan.FromMinutes(50));

        Assert.Equal(now.AddMinutes(28), state.EndsAtUtc);
        Assert.Equal(0, state.PausedRemainingTicks);
        Assert.Equal(TimeSpan.FromMinutes(25).Ticks, state.PlannedDurationTicks);
    }

    [Fact]
    public void FocusCompletionStartsBreakFromTheOriginalDeadline()
    {
        var now = DateTimeOffset.UtcNow;
        var state = new FocusSessionState();
        FocusSessionClock.Start(state, now, TimeSpan.FromMinutes(25));

        var transition = FocusSessionClock.Advance(state, now.AddMinutes(27), TimeSpan.FromMinutes(5));

        Assert.Equal(FocusSessionTransition.FocusCompleted, transition);
        Assert.True(state.IsBreak);
        Assert.Equal(now.AddMinutes(30), state.EndsAtUtc);
        Assert.Equal(1, state.CompletedFocusSessions);
    }

    [Fact]
    public void RestartAfterTheWholeBreakDoesNotStartAStaleBreak()
    {
        var now = DateTimeOffset.UtcNow;
        var state = new FocusSessionState();
        FocusSessionClock.Start(state, now, TimeSpan.FromMinutes(25));

        var transition = FocusSessionClock.Advance(state, now.AddMinutes(40), TimeSpan.FromMinutes(5));

        Assert.Equal(FocusSessionTransition.FocusAndBreakCompleted, transition);
        Assert.Null(state.EndsAtUtc);
        Assert.False(state.IsBreak);
        Assert.Equal(1, state.CompletedFocusSessions);
    }

    [Fact]
    public void BreakCompletionResetsTheRunningPhaseButKeepsStatistics()
    {
        var now = DateTimeOffset.UtcNow;
        var state = new FocusSessionState { IsBreak = true, CompletedFocusSessions = 4, EndsAtUtc = now };

        var transition = FocusSessionClock.Advance(state, now.AddSeconds(1), TimeSpan.FromMinutes(5));

        Assert.Equal(FocusSessionTransition.BreakCompleted, transition);
        Assert.Null(state.EndsAtUtc);
        Assert.Equal(4, state.CompletedFocusSessions);
    }

    [Fact]
    public void ResetKeepsTheCompletedSessionCounter()
    {
        var state = new FocusSessionState
        {
            EndsAtUtc = DateTimeOffset.UtcNow.AddMinutes(3),
            IsBreak = true,
            PausedRemainingTicks = 10,
            CompletedFocusSessions = 9
        };

        FocusSessionClock.Reset(state);

        Assert.Null(state.EndsAtUtc);
        Assert.False(state.IsBreak);
        Assert.Equal(0, state.PausedRemainingTicks);
        Assert.Equal(0, state.PlannedDurationTicks);
        Assert.Equal(9, state.CompletedFocusSessions);
    }

    [Fact]
    public void CompletedSessionUsesTheScheduledDeadlineAndPlannedDuration()
    {
        var now = DateTimeOffset.UtcNow;
        var deadline = now.AddMinutes(-2);
        var state = new FocusSessionState
        {
            EndsAtUtc = deadline,
            PlannedDurationTicks = TimeSpan.FromMinutes(25).Ticks
        };

        var completed = FocusSessionClock.GetCompletedSession(state, now);

        Assert.Equal(new FocusSessionRecord(deadline, TimeSpan.FromMinutes(25).Ticks), completed);
    }

    [Fact]
    public void BreakAndUnexpiredFocusDoNotCreateCompletionRecords()
    {
        var now = DateTimeOffset.UtcNow;
        var state = new FocusSessionState
        {
            EndsAtUtc = now.AddMinutes(1),
            PlannedDurationTicks = TimeSpan.FromMinutes(25).Ticks
        };

        Assert.Null(FocusSessionClock.GetCompletedSession(state, now));

        state.IsBreak = true;
        state.EndsAtUtc = now.AddMinutes(-1);
        Assert.Null(FocusSessionClock.GetCompletedSession(state, now));
    }

    [Fact]
    public void GetRemainingUsesTheDeadlineRatherThanAssumingTimerTicks()
    {
        var now = DateTimeOffset.UtcNow;
        var state = new FocusSessionState { EndsAtUtc = now.AddSeconds(45) };

        Assert.Equal(TimeSpan.FromSeconds(45),
            FocusSessionClock.GetRemaining(state, now, TimeSpan.FromMinutes(25)));
    }
}
