namespace NexaIsland.Core.Lyrics;

public enum LyricsKind
{
    None,
    Synced,
    Plain
}

/// <summary>
/// Represents synchronized or plain lyrics without imposing a UI dependency.
/// Only Synced documents have timestamped lines.
/// </summary>
public sealed record LyricsDocument(
    LyricsKind Kind,
    IReadOnlyList<LyricLine> SyncedLines,
    IReadOnlyList<string> PlainLines)
{
    public static LyricsDocument Empty { get; } = new(
        LyricsKind.None,
        Array.Empty<LyricLine>(),
        Array.Empty<string>());

    public static LyricsDocument FromSynced(IReadOnlyList<LyricLine> lines) =>
        lines.Count == 0
            ? Empty
            : new LyricsDocument(LyricsKind.Synced, lines, Array.Empty<string>());

    public static LyricsDocument FromPlain(IReadOnlyList<string> lines) =>
        lines.Count == 0
            ? Empty
            : new LyricsDocument(LyricsKind.Plain, Array.Empty<LyricLine>(), lines);
}
