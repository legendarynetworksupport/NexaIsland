using NexaIsland.Core.Models;
using NexaIsland.Core.Water;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class WaterIntakeServiceTests
{
    [Fact]
    public void AddEntryRecordsAmountAndRemovesEntriesOutsideRetentionWindow()
    {
        var now = new DateTime(2026, 12, 5, 12, 0, 0);
        var entries = new List<WaterEntry>
        {
            new() { Time = now.AddDays(-366), Milliliters = 250 },
            new() { Time = now.AddDays(-1), Milliliters = 150 }
        };

        var added = WaterIntakeService.AddEntry(entries, 500, now, TimeSpan.FromDays(365));

        Assert.True(added);
        Assert.Equal(2, entries.Count);
        Assert.Equal(150, entries[0].Milliliters);
        Assert.Equal(500, entries[1].Milliliters);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(49)]
    [InlineData(2001)]
    public void AddEntryRejectsInvalidAmount(int amount)
    {
        var entries = new List<WaterEntry>();

        Assert.False(WaterIntakeService.AddEntry(entries, amount, DateTime.Now, TimeSpan.FromDays(365)));
        Assert.Empty(entries);
    }

    [Fact]
    public void AddEntryRejectsNegativeRetention()
    {
        var entries = new List<WaterEntry>();
        Assert.False(WaterIntakeService.AddEntry(entries, 250, DateTime.Now, TimeSpan.FromDays(-1)));
        Assert.Empty(entries);
    }

    [Fact]
    public void UndoLastEntryRemovesTheLatestTimestamp()
    {
        var first = new WaterEntry { Time = new DateTime(2026, 12, 5, 8, 0, 0), Milliliters = 150 };
        var last = new WaterEntry { Time = new DateTime(2026, 12, 5, 10, 0, 0), Milliliters = 250 };
        var entries = new List<WaterEntry> { last, first };

        Assert.True(WaterIntakeService.UndoLastEntry(entries));
        Assert.Single(entries);
        Assert.Same(first, entries[0]);
        Assert.False(WaterIntakeService.UndoLastEntry([]));
    }

    [Fact]
    public void DailyTotalUsesLocalCalendarDateOnly()
    {
        var entries = new[]
        {
            new WaterEntry { Time = new DateTime(2026, 12, 5, 8, 0, 0), Milliliters = 250 },
            new WaterEntry { Time = new DateTime(2026, 12, 5, 21, 0, 0), Milliliters = 500 },
            new WaterEntry { Time = new DateTime(2026, 12, 4, 23, 59, 0), Milliliters = 1000 }
        };

        Assert.Equal(750, WaterIntakeService.GetDailyTotal(entries, new DateTime(2026, 12, 5, 0, 0, 0)));
    }

    [Fact]
    public void DailyHistoryContainsZeroDaysAndSevenCalendarDates()
    {
        var entries = new[]
        {
            new WaterEntry { Time = new DateTime(2026, 12, 1, 8, 0, 0), Milliliters = 250 },
            new WaterEntry { Time = new DateTime(2026, 12, 5, 9, 0, 0), Milliliters = 500 }
        };

        var history = WaterIntakeService.GetDailyHistory(entries, new DateTime(2026, 12, 5));

        Assert.Equal(7, history.Count);
        Assert.Equal(new DateTime(2026, 11, 29), history[0].Date);
        Assert.Equal(250, history[2].Milliliters);
        Assert.Equal(0, history[5].Milliliters);
        Assert.Equal(500, history[6].Milliliters);
    }

    [Theory]
    [InlineData(0, 2000, 0)]
    [InlineData(500, 2000, 25)]
    [InlineData(2000, 2000, 100)]
    [InlineData(2500, 2000, 100)]
    [InlineData(-100, 2000, 0)]
    [InlineData(500, 0, 0)]
    public void ProgressIsBounded(int total, int goal, int expected)
    {
        Assert.Equal(expected, WaterIntakeService.GetProgressPercent(total, goal));
    }

    [Fact]
    public void NormalizeFiltersInvalidEntriesAndSortsByTime()
    {
        var late = new WaterEntry { Time = new DateTime(2026, 12, 5, 10, 0, 0), Milliliters = 250 };
        var early = new WaterEntry { Time = new DateTime(2026, 12, 5, 8, 0, 0), Milliliters = 500 };
        WaterEntry? invalid = new() { Time = DateTime.Today, Milliliters = 0 };

        var normalized = WaterIntakeService.Normalize([late, null, invalid, early]);

        Assert.Equal(new[] { early, late }, normalized);
    }
}
