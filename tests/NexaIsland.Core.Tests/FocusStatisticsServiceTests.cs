using NexaIsland.Core.Focus;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class FocusStatisticsServiceTests
{
    [Fact]
    public void NormalizeDropsExpiredFutureAndInvalidRecordsAndKeepsNewestThousand()
    {
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var records = Enumerable.Range(0, 1002)
            .Select(index => new FocusSessionRecord(
                now.AddDays(-100).AddMinutes(index),
                TimeSpan.FromMinutes(25).Ticks))
            .Concat([
                new FocusSessionRecord(now.AddDays(-366), TimeSpan.FromMinutes(25).Ticks),
                new FocusSessionRecord(now.AddMinutes(1), TimeSpan.FromMinutes(25).Ticks),
                new FocusSessionRecord(now, TimeSpan.FromSeconds(30).Ticks),
                new FocusSessionRecord(now, TimeSpan.FromHours(4).Ticks)
            ]);

        var normalized = FocusStatisticsService.Normalize(records, now);

        Assert.Equal(1000, normalized.Count);
        Assert.Equal(now.AddDays(-100).AddMinutes(2), normalized[0].CompletedAtUtc);
        Assert.Equal(now.AddDays(-100).AddMinutes(1001), normalized[^1].CompletedAtUtc);
    }

    [Fact]
    public void LastSevenDaysUseTheSuppliedLocalTimeZoneAndIncludeEmptyDays()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone(
            "UTC+07", TimeSpan.FromHours(7), "UTC+07", "UTC+07");
        var now = new DateTimeOffset(2026, 12, 6, 18, 0, 0, TimeSpan.Zero);
        var records = new[]
        {
            new FocusSessionRecord(
                new DateTimeOffset(2026, 12, 6, 16, 30, 0, TimeSpan.Zero),
                TimeSpan.FromMinutes(25).Ticks),
            new FocusSessionRecord(
                new DateTimeOffset(2026, 12, 6, 17, 30, 0, TimeSpan.Zero),
                TimeSpan.FromMinutes(50).Ticks)
        };

        var days = FocusStatisticsService.GetLastSevenDays(records, now, zone);

        Assert.Equal(7, days.Count);
        Assert.Equal(new DateOnly(2026, 12, 1), days[0].Date);
        Assert.Equal(new DateOnly(2026, 12, 7), days[^1].Date);
        Assert.Equal(1, days[5].CompletedSessions);
        Assert.Equal(TimeSpan.FromMinutes(25), days[5].FocusDuration);
        Assert.Equal(1, days[6].CompletedSessions);
        Assert.Equal(TimeSpan.FromMinutes(50), days[6].FocusDuration);
        Assert.Equal(0, days[4].CompletedSessions);
    }

    [Fact]
    public void AddCompletedSessionReturnsNormalizedHistory()
    {
        var now = DateTimeOffset.UtcNow;
        var record = new FocusSessionRecord(now, TimeSpan.FromMinutes(25).Ticks);

        var updated = FocusStatisticsService.AddCompletedSession([], record, now);

        Assert.Single(updated);
        Assert.Equal(record, updated[0]);
    }
}
