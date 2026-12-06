using System.Text.RegularExpressions;

namespace NexaIsland.Core.Lyrics;

/// <summary>
/// Removes common video-platform suffixes from media-session metadata before lyric lookup.
/// The original title remains available to the UI; only the search query is normalized.
/// </summary>
public static class LyricsMetadataNormalizer
{
    private static readonly Regex WhitespaceRegex = new(
        @"\s+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex BracketedNoiseRegex = new(
        @"\s*[\(\[\{【](?:official\s+(?:music\s+)?(?:video|audio)|music\s+video|lyrics?(?:\s+video)?|visuali[sz]er|audio|hd|4k|mv)\s*[\)\]\}】]\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex TrailingNoiseRegex = new(
        @"[\s\-–—|]+(?:official\s+(?:music\s+)?(?:video|audio)|music\s+video|lyrics?(?:\s+video)?|visuali[sz]er|audio|hd|4k|mv)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string NormalizeTrackTitle(string? title)
    {
        var normalized = WhitespaceRegex.Replace(title ?? string.Empty, " ").Trim();
        for (var attempt = 0; attempt < 4 && normalized.Length > 0; attempt++)
        {
            var next = BracketedNoiseRegex.Replace(normalized, string.Empty);
            if (string.Equals(next, normalized, StringComparison.Ordinal))
                next = TrailingNoiseRegex.Replace(normalized, string.Empty);

            next = WhitespaceRegex.Replace(next, " ").Trim(' ', '-', '–', '—', '|');
            if (string.Equals(next, normalized, StringComparison.Ordinal))
                break;

            normalized = next;
        }

        return normalized;
    }

    public static string NormalizeArtist(string? artist)
    {
        var normalized = WhitespaceRegex.Replace(artist ?? string.Empty, " ").Trim();
        const string topicSuffix = " - Topic";
        if (normalized.EndsWith(topicSuffix, StringComparison.OrdinalIgnoreCase))
            normalized = normalized[..^topicSuffix.Length].TrimEnd();

        return normalized;
    }
}
