using Windows.Media.Control;
using Windows.Storage.Streams;
using NexaIsland.Models;
using NexaIsland.Integrations.Common;
using NexaIsland.Core.Lyrics;

namespace NexaIsland.Services;

public sealed class MediaSnapshot : EventArgs
{
    public string Title { get; init; } = "Chưa có nội dung đang phát";
    public string Artist { get; init; } = "Mở Spotify, trình duyệt hoặc trình phát nhạc";
    public string Album { get; init; } = "";
    public bool IsPlaying { get; init; }
    public TimeSpan Position { get; init; }
    public TimeSpan Duration { get; init; }
    public string Source { get; init; } = "";
    public byte[]? ThumbnailBytes { get; init; }
}

public sealed class MediaSessionService : IMusicProvider, IDisposable
{
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private int _refreshPending;
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;
    private TimeSpan _lastTimelinePosition;
    private DateTimeOffset _lastTimelineUpdate = DateTimeOffset.UtcNow;
    private double _playbackRate = 1d;
    private bool _isPlaying;
    private string _lastArtworkKey = "";
    private byte[]? _lastArtworkBytes;
    private bool _started;
    private bool _disposed;

    public event EventHandler<MediaSnapshot>? Changed;
    public MusicProviderKind Kind => MusicProviderKind.WindowsMedia;
    public MediaSnapshot Current { get; private set; } = new();

    public async Task<MusicPlaybackState?> GetPlaybackAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await RefreshAsync().ConfigureAwait(false);
        var snapshot = Current;
        if (string.IsNullOrWhiteSpace(snapshot.Title) || snapshot.Title == "Chưa có nội dung đang phát") return null;
        var track = new MusicTrack(snapshot.Source, snapshot.Title, snapshot.Artist, snapshot.Album,
            null, null, snapshot.Duration > TimeSpan.Zero ? snapshot.Duration : null, snapshot.IsPlaying);
        return new MusicPlaybackState(Kind, track, CurrentPosition, snapshot.IsPlaying);
    }

    public TimeSpan CurrentPosition => EstimatePosition(Current.Duration);

    private TimeSpan EstimatePosition(TimeSpan duration)
    {
        var position = _lastTimelinePosition;
        if (_isPlaying)
        {
            var elapsed = DateTimeOffset.UtcNow - _lastTimelineUpdate;
            if (elapsed > TimeSpan.Zero && elapsed < TimeSpan.FromMinutes(5))
                position += TimeSpan.FromTicks((long)(elapsed.Ticks * Math.Clamp(_playbackRate, 0d, 4d)));
        }

        if (position < TimeSpan.Zero) return TimeSpan.Zero;
        return duration > TimeSpan.Zero && position > duration ? duration : position;
    }

    public async Task StartAsync()
    {
        if (_started || _disposed) return;
        try
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            if (_disposed) return;
            _manager = manager;
            _manager.CurrentSessionChanged += Manager_CurrentSessionChanged;
            _manager.SessionsChanged += Manager_SessionsChanged;
            _started = true;
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            _started = false;
            CrashLogger.Write("Media", ex, "Could not initialize Windows Media Session integration.");
            Publish(new MediaSnapshot
            {
                Title = "Không đọc được phiên nhạc",
                Artist = "Windows không cung cấp media session cho ứng dụng này"
            });
        }
    }

    private async void Manager_CurrentSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args)
        => await RefreshSafelyAsync();

    private async void Manager_SessionsChanged(GlobalSystemMediaTransportControlsSessionManager sender, SessionsChangedEventArgs args)
        => await RefreshSafelyAsync();

    private async void Session_MediaPropertiesChanged(GlobalSystemMediaTransportControlsSession sender, MediaPropertiesChangedEventArgs args)
        => await RefreshSafelyAsync();

    private async void Session_PlaybackInfoChanged(GlobalSystemMediaTransportControlsSession sender, PlaybackInfoChangedEventArgs args)
        => await RefreshSafelyAsync();

    private async void Session_TimelinePropertiesChanged(GlobalSystemMediaTransportControlsSession sender, TimelinePropertiesChangedEventArgs args)
        => await RefreshSafelyAsync();

    private async Task RefreshSafelyAsync()
    {
        try { await RefreshAsync(); }
        catch (Exception ex) { CrashLogger.Write("Media", ex, "Media change event refresh failed."); }
    }

    public async Task RefreshAsync()
    {
        if (_disposed) return;
        if (!await _refreshGate.WaitAsync(0))
        {
            // Windows may raise multiple timeline/media notifications in a burst.
            // Keep just one pending refresh instead of queueing every intermediate event.
            Interlocked.Exchange(ref _refreshPending, 1);
            return;
        }

        try
        {
            do
            {
                Interlocked.Exchange(ref _refreshPending, 0);
                await RefreshCoreAsync();
            }
            while (!_disposed && Interlocked.Exchange(ref _refreshPending, 0) == 1);
        }
        finally
        {
            _refreshGate.Release();
            if (!_disposed && Interlocked.Exchange(ref _refreshPending, 0) == 1)
                _ = RefreshAsync();
        }
    }

    private GlobalSystemMediaTransportControlsSession? GetPreferredSession()
    {
        if (_manager is null) return null;

        var current = _manager.GetCurrentSession();
        if (IsPlaying(current)) return current;

        // Browsers sometimes keep multiple media sessions alive. If Windows' current
        // session is paused/empty, prefer another session that is actually playing.
        try
        {
            return _manager.GetSessions().FirstOrDefault(IsPlaying) ?? current;
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Media", ex, "Could not inspect all Windows media sessions; using the current session.");
            return current;
        }
    }

    private static bool IsPlaying(GlobalSystemMediaTransportControlsSession? session)
    {
        if (session is null) return false;
        try
        {
            return session.GetPlaybackInfo().PlaybackStatus ==
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<byte[]?> ReadThumbnailAsync(IRandomAccessStreamReference? thumbnail)
    {
        if (thumbnail is null) return null;
        try
        {
            using var stream = await thumbnail.OpenReadAsync();
            if (stream.Size is 0 or > 4 * 1024 * 1024) return null;
            using var reader = new DataReader(stream.GetInputStreamAt(0));
            var loaded = await reader.LoadAsync((uint)stream.Size);
            if (loaded == 0) return null;
            var bytes = new byte[checked((int)loaded)];
            reader.ReadBytes(bytes);
            return bytes;
        }
        catch (Exception ex)
        {
            CrashLogger.Write("MediaArtwork", ex, "Could not read the active media artwork; continuing without a cover image.");
            return null;
        }
    }

    private async Task RefreshCoreAsync()
    {
        if (_disposed) return;
        try
        {
            var next = GetPreferredSession();
            if (!ReferenceEquals(next, _session))
            {
                if (_session is not null)
                {
                    _session.MediaPropertiesChanged -= Session_MediaPropertiesChanged;
                    _session.PlaybackInfoChanged -= Session_PlaybackInfoChanged;
                    _session.TimelinePropertiesChanged -= Session_TimelinePropertiesChanged;
                }

                _session = next;
                _lastArtworkKey = "";
                _lastArtworkBytes = null;
                if (_session is not null)
                {
                    _session.MediaPropertiesChanged += Session_MediaPropertiesChanged;
                    _session.PlaybackInfoChanged += Session_PlaybackInfoChanged;
                    _session.TimelinePropertiesChanged += Session_TimelinePropertiesChanged;
                }
            }

            if (_session is null)
            {
                _isPlaying = false;
                _lastTimelinePosition = TimeSpan.Zero;
                _lastArtworkKey = "";
                _lastArtworkBytes = null;
                Publish(new MediaSnapshot());
                return;
            }

            var properties = await _session.TryGetMediaPropertiesAsync();
            var artworkKey = properties.Title + "\0" + properties.Artist + "\0" + properties.AlbumTitle;
            if (!string.Equals(artworkKey, _lastArtworkKey, StringComparison.Ordinal))
            {
                _lastArtworkKey = artworkKey;
                _lastArtworkBytes = await ReadThumbnailAsync(properties.Thumbnail);
            }
            var thumbnailBytes = _lastArtworkBytes;
            var playback = _session.GetPlaybackInfo();
            var timeline = _session.GetTimelineProperties();
            var duration = timeline.EndTime >= timeline.StartTime ? timeline.EndTime - timeline.StartTime : TimeSpan.Zero;
            _lastTimelinePosition = timeline.Position < TimeSpan.Zero ? TimeSpan.Zero : timeline.Position;
            _lastTimelineUpdate = timeline.LastUpdatedTime == default ? DateTimeOffset.UtcNow : timeline.LastUpdatedTime;
            _playbackRate = playback.PlaybackRate ?? 1d;
            _isPlaying = playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

            Publish(new MediaSnapshot
            {
                Title = string.IsNullOrWhiteSpace(properties.Title) ? "Không rõ tên bài hát" : properties.Title,
                Artist = string.IsNullOrWhiteSpace(properties.Artist) ? "Không rõ nghệ sĩ" : properties.Artist,
                Album = properties.AlbumTitle ?? "",
                IsPlaying = _isPlaying,
                Position = EstimatePosition(duration),
                Duration = duration,
                Source = _session.SourceAppUserModelId ?? "",
                ThumbnailBytes = thumbnailBytes
            });
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Media", ex, "Could not refresh the active media session.");
        }
    }

    public async Task TogglePlayPauseAsync()
    {
        try { if (!_disposed && _session is not null) await _session.TryTogglePlayPauseAsync(); }
        catch (Exception ex) { CrashLogger.Write("Media", ex, "Play/pause command failed."); }
    }

    public async Task NextAsync()
    {
        try { if (!_disposed && _session is not null) await _session.TrySkipNextAsync(); }
        catch (Exception ex) { CrashLogger.Write("Media", ex, "Next-track command failed."); }
    }

    public async Task PreviousAsync()
    {
        try { if (!_disposed && _session is not null) await _session.TrySkipPreviousAsync(); }
        catch (Exception ex) { CrashLogger.Write("Media", ex, "Previous-track command failed."); }
    }

    public async Task SeekAsync(TimeSpan position)
    {
        try
        {
            if (_disposed || _session is null) return;
            var target = position < TimeSpan.Zero ? TimeSpan.Zero : position;
            if (Current.Duration > TimeSpan.Zero && target > Current.Duration) target = Current.Duration;
            await _session.TryChangePlaybackPositionAsync(target.Ticks);
        }
        catch (Exception ex) { CrashLogger.Write("Media", ex, "Seek command failed."); }
    }

    private void Publish(MediaSnapshot snapshot)
    {
        var previous = Current;
        Current = snapshot;

        // Playback position is extrapolated by CurrentPosition and the visible-page
        // timer. Position-only updates do not need another WPF layout/dispatcher pass.
        var artworkUnchanged =
            previous.ThumbnailBytes is null && snapshot.ThumbnailBytes is null ||
            previous.ThumbnailBytes is not null && snapshot.ThumbnailBytes is not null &&
            previous.ThumbnailBytes.AsSpan().SequenceEqual(snapshot.ThumbnailBytes);

        if (previous.Title == snapshot.Title &&
            previous.Artist == snapshot.Artist &&
            previous.Album == snapshot.Album &&
            previous.IsPlaying == snapshot.IsPlaying &&
            previous.Duration == snapshot.Duration &&
            previous.Source == snapshot.Source &&
            artworkUnchanged)
            return;

        Changed?.Invoke(this, snapshot);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            if (_manager is not null)
            {
                _manager.CurrentSessionChanged -= Manager_CurrentSessionChanged;
                _manager.SessionsChanged -= Manager_SessionsChanged;
            }
            if (_session is not null)
            {
                _session.MediaPropertiesChanged -= Session_MediaPropertiesChanged;
                _session.PlaybackInfoChanged -= Session_PlaybackInfoChanged;
                _session.TimelinePropertiesChanged -= Session_TimelinePropertiesChanged;
            }
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Media", ex, "Could not detach all Windows Media Session handlers.");
        }

        _session = null;
        _manager = null;
    }
}
