namespace NexaIsland.Core.Lyrics;

/// <summary>Normalizes plain, unsynchronized lyric text into display-ready lines.</summary>
public static class PlainLyricsParser
{
    public static IReadOnlyList<string> Parse(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
            return Array.Empty<string>();

        var normalized = source.TrimStart('\uFEFF')
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');

        var lines = normalized.Split('\n')
            .Select(line => line.Trim())
            .ToList();

        while (lines.Count > 0 && lines[0].Length == 0)
            lines.RemoveAt(0);

        while (lines.Count > 0 && lines[^1].Length == 0)
            lines.RemoveAt(lines.Count - 1);

        return lines.Count == 0 ? Array.Empty<string>() : lines.ToArray();
    }
}
