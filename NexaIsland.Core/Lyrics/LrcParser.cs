using System.Globalization;
using System.Text.RegularExpressions;

namespace NexaIsland.Core.Lyrics;

public sealed record LyricLine(TimeSpan Time, string Text);

/// <summary>Parses common LRC timestamps without any Windows or UI dependencies.</summary>
public static partial class LrcParser
{
    private static readonly Regex TimestampRegex = TimestampPattern();
    private static readonly Regex OffsetRegex = OffsetPattern();

    public static IReadOnlyList<LyricLine> Parse(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
            return Array.Empty<LyricLine>();

        var lines = new List<(LyricLine Line, int Order)>();
        var offsetMilliseconds = 0;
        var order = 0;

        foreach (var rawLine in source.Replace("\r\n", "\n", StringComparison.Ordinal)
                                     .Replace('\r', '\n')
                                     .Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0)
                continue;

            var offsetMatch = OffsetRegex.Match(line);
            if (offsetMatch.Success)
            {
                if (int.TryParse(offsetMatch.Groups[1].Value, NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out var parsedOffset))
                    offsetMilliseconds = parsedOffset;
                continue;
            }

            // Metadata tags (artist/title/album/author/by/re/time) are not lyric lines.
            if (line.StartsWith("[ar:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("[ti:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("[al:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("[au:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("[by:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("[re:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("[ve:", StringComparison.OrdinalIgnoreCase))
                continue;

            var matches = TimestampRegex.Matches(line);
            if (matches.Count == 0)
                continue;

            var text = line[ matches[^1].Index + matches[^1].Length.. ].Trim();
            if (text.Length == 0)
                text = "♪";

            foreach (Match match in matches)
            {
                if (!TryParseTimestamp(match, out var timestamp))
                    continue;

                timestamp = timestamp.Add(TimeSpan.FromMilliseconds(offsetMilliseconds));
                if (timestamp < TimeSpan.Zero)
                    timestamp = TimeSpan.Zero;

                lines.Add((new LyricLine(timestamp, text), order++));
            }
        }

        return lines.OrderBy(x => x.Line.Time)
                    .ThenBy(x => x.Order)
                    .Select(x => x.Line)
                    .ToArray();
    }

    private static bool TryParseTimestamp(Match match, out TimeSpan timestamp)
    {
        timestamp = TimeSpan.Zero;
        if (!int.TryParse(match.Groups["minutes"].Value, NumberStyles.None,
                CultureInfo.InvariantCulture, out var minutes) ||
            !int.TryParse(match.Groups["seconds"].Value, NumberStyles.None,
                CultureInfo.InvariantCulture, out var seconds) || seconds > 59)
            return false;

        var fraction = match.Groups["fraction"].Value;
        var milliseconds = fraction.Length switch
        {
            1 when int.TryParse(fraction, NumberStyles.None, CultureInfo.InvariantCulture, out var tenths) => tenths * 100,
            2 when int.TryParse(fraction, NumberStyles.None, CultureInfo.InvariantCulture, out var hundredths) => hundredths * 10,
            3 when int.TryParse(fraction, NumberStyles.None, CultureInfo.InvariantCulture, out var millis) => millis,
            _ => 0
        };

        timestamp = TimeSpan.FromMinutes(minutes) + TimeSpan.FromSeconds(seconds) +
                    TimeSpan.FromMilliseconds(milliseconds);
        return true;
    }

    [GeneratedRegex(@"\[(?<minutes>\d{1,3}):(?<seconds>\d{2})(?:[.:](?<fraction>\d{1,3}))?\]", RegexOptions.CultureInvariant)]
    private static partial Regex TimestampPattern();

    [GeneratedRegex(@"^\[offset:\s*(-?\d+)\]$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OffsetPattern();
}
