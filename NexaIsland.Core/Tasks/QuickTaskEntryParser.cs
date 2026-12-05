using System.Globalization;
using System.Text.RegularExpressions;

namespace NexaIsland.Core.Tasks;

public sealed record QuickTaskEntry(string Title, DateTime? DueAt, TimeOnly? TimeOfDay);

/// <summary>
/// Parses small, explicit date/time tokens from a task title:
/// #today, #tomorrow, #yyyy-MM-dd and @HH:mm.
/// Unrecognized text is preserved and never silently discarded.
/// </summary>
public static partial class QuickTaskEntryParser
{
    private static readonly Regex DateToken = new(
        @"(?<!\\S)#(?<date>today|tomorrow|\\d{4}-\\d{2}-\\d{2})(?!\\S)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex TimeToken = new(
        @"(?<!\\S)@(?<time>\\d{1,2}:\\d{2})(?!\\S)",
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
            if (!TimeOnly.TryParseExact(timeMatch.Groups["time"].Value,
                    ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTime))
                return new QuickTaskEntry(original, null, null);
            time = parsedTime;
        }

        if (dueDate is null && time is not null)
            dueDate = localNow.Date;

        if (dateMatch.Success || timeMatch.Success)
        {
            var title = original;
            if (dateMatch.Success) title = title.Remove(dateMatch.Index, dateMatch.Length);
            if (timeMatch.Success)
            {
                // DateToken removal may have shifted the time token's index.
                var currentTimeMatch = TimeToken.Match(title);
                if (currentTimeMatch.Success)
                    title = title.Remove(currentTimeMatch.Index, currentTimeMatch.Length);
            }

            title = Regex.Replace(title, @"\\s{2,}", " ").Trim();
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
        return TimeOnly.TryParseExact(value?.Trim(), ["H:mm", "HH:mm"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }
}
