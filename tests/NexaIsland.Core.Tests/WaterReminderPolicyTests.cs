using NexaIsland.Core.Water;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class WaterReminderPolicyTests
{
    private static readonly TimeSpan Start = new(8, 0, 0);
    private static readonly TimeSpan End = new(22, 0, 0);

    [Fact]
    public void FirstReminderBeforeWindowOpensIsDeferredToOpening()
    {
        var now = new DateTime(2026, 12, 6, 7, 30, 0);
        var next = WaterReminderPolicy.GetNextReminderAt(now, null, Start, End, 60, 0, 2000);
        Assert.Equal(new DateTime(2026, 12, 6, 8, 0, 0), next);
    }

    [Fact]
    public void FirstReminderInsideWindowCanBeShownImmediately()
    {
        var now = new DateTime(2026, 12, 6, 9, 15, 0);
        var next = WaterReminderPolicy.GetNextReminderAt(now, null, Start, End, 60, 0, 2000);
        Assert.Equal(now, next);
        Assert.True(WaterReminderPolicy.IsReminderDue(now, null, Start, End, 60, 0, 2000));
    }

    [Fact]
    public void WindowStartIsInclusiveAndWindowEndIsExclusive()
    {
        var start = new DateTime(2026, 12, 6, 8, 0, 0);
        var end = new DateTime(2026, 12, 6, 22, 0, 0);

        Assert.True(WaterReminderPolicy.IsInsideWindow(start, Start, End));
        Assert.False(WaterReminderPolicy.IsInsideWindow(end, Start, End));
        Assert.False(WaterReminderPolicy.IsInsideWindow(
            new DateTime(2026, 12, 7, 6, 0, 0), new TimeSpan(20, 0, 0), new TimeSpan(6, 0, 0)));
    }

    [Fact]
    public void ReminderIntervalIsMeasuredFromLastReminder()
    {
        var last = new DateTime(2026, 12, 6, 9, 0, 0);
        var now = last.AddMinutes(20);
        var next = WaterReminderPolicy.GetNextReminderAt(now, last, Start, End, 45, 500, 2000);
        Assert.Equal(last.AddMinutes(45), next);
        Assert.False(WaterReminderPolicy.IsReminderDue(now, last, Start, End, 45, 500, 2000));
        Assert.True(WaterReminderPolicy.IsReminderDue(last.AddMinutes(45), last, Start, End, 45, 500, 2000));
    }

    [Fact]
    public void RecentWaterIntakeDefersNextReminder()
    {
        var now = new DateTime(2026, 12, 6, 9, 15, 0);
        var lastReminder = new DateTime(2026, 12, 6, 8, 0, 0);
        var lastWaterIntake = new DateTime(2026, 12, 6, 8, 50, 0);

        var next = WaterReminderPolicy.GetNextReminderAt(
            now, lastReminder, Start, End, 60, 750, 2000, lastWaterIntake);

        Assert.Equal(new DateTime(2026, 12, 6, 9, 50, 0), next);
        Assert.False(WaterReminderPolicy.IsReminderDue(
            now, lastReminder, Start, End, 60, 750, 2000, lastWaterIntake));
        var dueAt = next ?? throw new InvalidOperationException("Expected a scheduled reminder.");
        Assert.True(WaterReminderPolicy.IsReminderDue(
            dueAt, lastReminder, Start, End, 60, 750, 2000, lastWaterIntake));
    }

    [Fact]
    public void ReminderAfterWindowEndMovesToNextDayOpening()
    {
        var now = new DateTime(2026, 12, 6, 21, 50, 0);
        var last = new DateTime(2026, 12, 6, 21, 0, 0);
        var next = WaterReminderPolicy.GetNextReminderAt(now, last, Start, End, 60, 500, 2000);
        Assert.Equal(new DateTime(2026, 12, 7, 8, 0, 0), next);
    }

    [Fact]
    public void OvernightWindowIncludesBothSidesOfMidnight()
    {
        var start = new TimeSpan(20, 0, 0);
        var end = new TimeSpan(6, 0, 0);
        var beforeMidnight = new DateTime(2026, 12, 6, 23, 30, 0);
        var afterMidnight = new DateTime(2026, 12, 7, 5, 30, 0);
        Assert.True(WaterReminderPolicy.IsInsideWindow(beforeMidnight, start, end));
        Assert.True(WaterReminderPolicy.IsInsideWindow(afterMidnight, start, end));
        Assert.False(WaterReminderPolicy.IsInsideWindow(new DateTime(2026, 12, 7, 12, 0, 0), start, end));
    }

    [Fact]
    public void OvernightReminderDuringDaytimeWaitsForEveningOpening()
    {
        var now = new DateTime(2026, 12, 6, 7, 0, 0);
        var next = WaterReminderPolicy.GetNextReminderAt(
            now, null, new TimeSpan(20, 0, 0), new TimeSpan(6, 0, 0), 60, 0, 2000);
        Assert.Equal(new DateTime(2026, 12, 6, 20, 0, 0), next);
    }

    [Fact]
    public void OvernightReminderCanContinueAfterMidnight()
    {
        var last = new DateTime(2026, 12, 7, 4, 0, 0);
        var now = new DateTime(2026, 12, 7, 4, 30, 0);
        var next = WaterReminderPolicy.GetNextReminderAt(
            now, last, new TimeSpan(20, 0, 0), new TimeSpan(6, 0, 0), 60, 500, 2000);
        Assert.Equal(new DateTime(2026, 12, 7, 5, 0, 0), next);
    }

    [Fact]
    public void EqualWindowBoundariesMeanAllDay()
    {
        var now = new DateTime(2026, 12, 6, 23, 30, 0);
        var boundary = new TimeSpan(8, 0, 0);
        Assert.True(WaterReminderPolicy.IsInsideWindow(now, boundary, boundary));
        Assert.Equal(now, WaterReminderPolicy.GetNextReminderAt(now, null, boundary, boundary, 60, 0, 2000));
    }

    [Fact]
    public void GoalReachedDisablesReminderAndNextSchedule()
    {
        var now = new DateTime(2026, 12, 6, 10, 0, 0);
        Assert.False(WaterReminderPolicy.IsReminderDue(now, null, Start, End, 60, 2000, 2000));
        Assert.Null(WaterReminderPolicy.GetNextReminderAt(now, null, Start, End, 60, 2000, 2000));
    }

    [Theory]
    [InlineData(1, 15)]
    [InlineData(15, 15)]
    [InlineData(60, 60)]
    [InlineData(240, 240)]
    [InlineData(999, 240)]
    public void ReminderIntervalIsBounded(int input, int expected)
    {
        Assert.Equal(expected, WaterReminderPolicy.NormalizeIntervalMinutes(input));
    }
}
