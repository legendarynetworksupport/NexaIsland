using System.Globalization;
using System.Text.RegularExpressions;

namespace NexaIsland.Core.Tasks;

public sealed record QuickTaskEntry(string Title, DateTime? DueAt, TimeOnly? TimeOfDay);

/// <summary>
/// Parses explicit date/time tokens from a task title: #today, #tomorrow,
/// #yyyy-MM-dd and @HH:mm. Unrecognized text is preserved as part of the title.
/// </summary>
public static class QuickTaskEntryParser
{
    private static readonly Regex DateToken = new(
        @"(?<!\S)#(?<date>today|tomorrow|\d{4}-\d{2}-\d{2})(?!\S)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex TimeToken = new(
        @"(?<!\S)@(?<time>\d{1,2}:\d{2})(?!\S)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static QuickTaskEntry Parse(string? input, DateTime localNow)
    {
        var original = input?.Trim() ?? string.Empty;
        if (original.Length == 0)
            return new QuickTaskEntry(string.Empty, null, null);

        var dateMatch = DateToken.Match(original);
        var timeMatch = TimeToken.Match(original);
        DateTime? dueDate = null;
        TimeOnly? time = null;

        if (dateMatch.Success)
        {
            var token = dateMatch.Groups["date"].Value;
            if (token.Equals("today", StringComparison.OrdinalIgnoreCase))
                dueDate = localNow.Date;
            else if (token.Equals("tomorrow", StringComparison.OrdinalIgnoreCase))
                dueDate = localNow.Date.AddDays(1);
            else if (DateTime.TryParseExact(token, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                         DateTimeStyles.None, out var parsedDate))
                dueDate = parsedDate.Date;
            else
                return new QuickTaskEntry(original, null, null);
        }

        if (timeMatch.Success)
        {
            if (!TryParseTime(timeMatch.Groups["time"].Value, out var parsedTime))
                return new QuickTaskEntry(original, null, null);
            time = parsedTime;
        }

        if (dueDate is null && time is not null)
            dueDate = localNow.Date;

        if (dateMatch.Success || timeMatch.Success)
        {
            var title = original;
            if (dateMatch.Success)
                title = title.Remove(dateMatch.Index, dateMatch.Length);

            // Re-run the time match after removing the date token because its index may shift.
            var currentTimeMatch = TimeToken.Match(title);
            if (currentTimeMatch.Success)
                title = title.Remove(currentTimeMatch.Index, currentTimeMatch.Length);

            title = Regex.Replace(title, @"\s{2,}", " ").Trim();
            if (title.Length == 0)
                return new QuickTaskEntry(original, null, null);

            var dueAt = dueDate!.Value.Date.Add((time ?? new TimeOnly(17, 0)).ToTimeSpan());
            return new QuickTaskEntry(title, dueAt, time);
        }

        return new QuickTaskEntry(original, null, null);
    }

    public static bool TryParseTime(string? value, out TimeOnly time)
    {
        time = default;
        var parts = value?.Trim().Split(':');
        if (parts is not { Length: 2 } ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var hour) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var minute) ||
            hour is < 0 or > 23 || minute is < 0 or > 59)
            return false;

        time = new TimeOnly(hour, minute);
        return true;
    }
}
