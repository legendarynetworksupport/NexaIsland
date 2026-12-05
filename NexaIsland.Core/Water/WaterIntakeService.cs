using NexaIsland.Core.Models;

namespace NexaIsland.Core.Water;

public sealed record WaterDayTotal(DateTime Date, int Milliliters);

/// <summary>
/// Platform-independent operations for persisted water-intake entries.
/// Dates are interpreted as local calendar dates by the caller.
/// </summary>
public static class WaterIntakeService
{
    public static List<WaterEntry> Normalize(IEnumerable<WaterEntry?>? entries)
    {
        return (entries ?? [])
            .Where(entry => entry is not null && entry.Milliliters > 0)
            .Select(entry => entry!)
            .OrderBy(entry => entry.Time)
            .ToList();
    }

    public static bool AddEntry(
        IList<WaterEntry> entries,
        int milliliters,
        DateTime time,
        TimeSpan retention)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (milliliters is < 50 or > 2000 || retention < TimeSpan.Zero)
            return false;

        entries.Add(new WaterEntry { Time = time, Milliliters = milliliters });
        var cutoff = time - retention;
        for (var index = entries.Count - 1; index >= 0; index--)
        {
            if (entries[index].Time < cutoff)
                entries.RemoveAt(index);
        }

        return true;
    }

    public static bool UndoLastEntry(IList<WaterEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (entries.Count == 0)
            return false;

        var latest = entries
            .Select((entry, index) => (Entry: entry, Index: index))
            .OrderByDescending(item => item.Entry.Time)
            .ThenByDescending(item => item.Index)
            .First();

        entries.RemoveAt(latest.Index);
        return true;
    }

    public static int GetDailyTotal(IEnumerable<WaterEntry> entries, DateTime localDate)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var date = localDate.Date;
        return entries
            .Where(entry => entry.Time.Date == date && entry.Milliliters > 0)
            .Sum(entry => entry.Milliliters);
    }

    public static int GetProgressPercent(int totalMilliliters, int goalMilliliters)
    {
        if (goalMilliliters <= 0 || totalMilliliters <= 0)
            return 0;

        return Math.Clamp((int)(100.0 * totalMilliliters / goalMilliliters), 0, 100);
    }

    public static IReadOnlyList<WaterDayTotal> GetDailyHistory(
        IEnumerable<WaterEntry> entries,
        DateTime endDate,
        int dayCount = 7)
    {
        ArgumentNullException.ThrowIfNull(entries);
        dayCount = Math.Clamp(dayCount, 1, 366);

        var end = endDate.Date;
        var firstDay = end.AddDays(-(dayCount - 1));
        var totals = entries
            .Where(entry => entry.Milliliters > 0 &&
                entry.Time.Date >= firstDay && entry.Time.Date <= end)
            .GroupBy(entry => entry.Time.Date)
            .ToDictionary(group => group.Key, group => group.Sum(entry => entry.Milliliters));

        return Enumerable.Range(0, dayCount)
            .Select(offset =>
            {
                var date = firstDay.AddDays(offset);
                return new WaterDayTotal(date, totals.GetValueOrDefault(date));
            })
            .ToArray();
    }
}
