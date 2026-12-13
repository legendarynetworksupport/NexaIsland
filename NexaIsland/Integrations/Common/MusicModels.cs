namespace NexaIsland.Integrations.Common;

public enum MusicProviderKind { Spotify, YouTube, YouTubeMusic, WindowsMedia }

public sealed record MusicTrack(
    string ProviderId,
    string Title,
    string Artist,
    string? Album,
    Uri? Artwork,
    Uri? WebUrl,
    TimeSpan? Duration,
    bool IsPlaying);

public sealed record MusicSearchResult(
    string Id,
    string Title,
    string Subtitle,
    Uri? Thumbnail,
    Uri WebUrl,
    bool? IsMadeForKids = null,
    bool? IsEmbeddable = null);

public sealed record MusicPlaybackState(
    MusicProviderKind Provider,
    MusicTrack? Track,
    TimeSpan? Position,
    bool IsPlaying,
    string? Message = null);

/// <summary>
/// A provider exposes only the operations it can perform through its supported API.
/// A missing capability must be represented as unsupported, never emulated by scraping.
/// </summary>
public interface IMusicProvider
{
    MusicProviderKind Kind { get; }
    Task<MusicPlaybackState?> GetPlaybackAsync(CancellationToken cancellationToken = default);
}
