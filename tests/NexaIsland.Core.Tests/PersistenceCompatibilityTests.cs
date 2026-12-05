using System.Text.Json;
using NexaIsland.Core.Models;
using NexaIsland.Core.Tasks;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class PersistenceCompatibilityTests
{
    [Fact]
    public void LegacyTaskJsonStillLoadsWithNoRecurrence()
    {
        const string json = """
            [
              {
                "Id": "a7b6bd71-5cce-4b91-8f48-1f84b06a2a90",
                "Title": "Prepare quarterly report",
                "DueAt": "2026-12-06T09:30:00",
                "IsDone": false,
                "ReminderShown": true
              }
            ]
            """;

        var tasks = JsonSerializer.Deserialize<List<IslandTask>>(json);

        var task = Assert.Single(tasks!);
        Assert.Equal("Prepare quarterly report", task.Title);
        Assert.Equal(new DateTime(2026, 12, 6, 9, 30, 0), task.DueAt);
        Assert.True(task.ReminderShown);
        Assert.Equal(TaskRecurrence.None, task.Recurrence);
        Assert.Equal(0, task.RecurrenceDayOfMonth);
    }

    [Fact]
    public void WaterJsonRetainsTheOriginalPropertyNamesAndValues()
    {
        const string json = """
            [
              { "Time": "2026-12-05T08:15:00", "Milliliters": 250 },
              { "Time": "2026-12-05T10:30:00", "Milliliters": 500 }
            ]
            """;

        var entries = JsonSerializer.Deserialize<List<WaterEntry>>(json);

        Assert.Equal(2, entries!.Count);
        Assert.Equal(250, entries[0].Milliliters);
        Assert.Equal(new DateTime(2026, 12, 5, 10, 30, 0), entries[1].Time);
    }

    [Fact]
    public void NewTaskJsonRoundTripsRecurrenceWithoutRenamingLegacyFields()
    {
        var task = new IslandTask
        {
            Id = Guid.Parse("a7b6bd71-5cce-4b91-8f48-1f84b06a2a90"),
            Title = "Monthly report",
            DueAt = new DateTime(2027, 2, 28, 9, 0, 0),
            Recurrence = TaskRecurrence.Monthly,
            RecurrenceDayOfMonth = 31
        };

        var json = JsonSerializer.Serialize(task);
        var roundTrip = JsonSerializer.Deserialize<IslandTask>(json);

        Assert.NotNull(roundTrip);
        Assert.Equal(task.Id, roundTrip.Id);
        Assert.Equal(task.Title, roundTrip.Title);
        Assert.Equal(task.DueAt, roundTrip.DueAt);
        Assert.Equal(task.Recurrence, roundTrip.Recurrence);
        Assert.Equal(31, roundTrip.RecurrenceDayOfMonth);
        Assert.Contains("\"ReminderShown\"", json);
        Assert.Contains("\"Recurrence\"", json);
    }
}
