using System.Collections.Concurrent;
using System.Net.Http;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using NexaIsland.Core.Lyrics;

namespace NexaIsland.Services;

public sealed class LyricsService
{
    private sealed record CacheEntry(DateTimeOffset CachedAtUtc, DateTimeOffset ExpiresAtUtc, LyricsDocument Document);
    private static readonly HttpClient Client = CreateClient();
    private static readonly ConcurrentDictionary<string, CacheEntry> Cache = new(StringComparer.OrdinalIgnoreCase);
    private const int MaximumCacheEntries = 64;

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("NexaIsland", AppVersion.Informational));
        return client;
    }

    public async Task<LyricsDocument> GetLyricsAsync(
        string title,
        string artist,
        CancellationToken cancellationToken = default,
        TimeSpan? duration = null,
        string album = "")
    {
        var queryTitle = LyricsMetadataNormalizer.NormalizeTrackTitle(title);
        var queryArtist = LyricsMetadataNormalizer.NormalizeArtist(artist);
        if (queryTitle.Length == 0)
            return LyricsDocument.Empty;

        var cacheKey = BuildCacheKey(queryTitle, queryArtist, album, duration);
        if (Cache.TryGetValue(cacheKey, out var cached))
        {
            if (cached.ExpiresAtUtc > DateTimeOffset.UtcNow)
                return cached.Document;
            Cache.TryRemove(cacheKey, out _);
        }

        var getUrl = $"https://lrclib.net/api/get?track_name={Uri.EscapeDataString(queryTitle)}&artist_name={Uri.EscapeDataString(queryArtist)}";
        if (!string.IsNullOrWhiteSpace(album))
            getUrl += $"&album_name={Uri.EscapeDataString(album)}";
        if (duration is { TotalSeconds: > 0 } trackDuration)
            getUrl += $"&duration={(int)Math.Round(trackDuration.TotalSeconds, MidpointRounding.AwayFromZero)}";

        LyricsDocument result;
        using var response = await SendWithSingleRetryAsync(getUrl, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            result = await SearchFallbackAsync(queryTitle, queryArtist, album, duration, cancellationToken);
        }
        else
        {
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            result = ParseDocument(json.RootElement);
        }

        StoreCache(cacheKey, result);
        return result;
    }

    /// <summary>Backwards-compatible access to timestamped lyrics for LRC-only callers.</summary>
    public async Task<IReadOnlyList<LyricLine>> GetSyncedLyricsAsync(
        string title,
        string artist,
        CancellationToken cancellationToken = default,
        TimeSpan? duration = null,
        string album = "")
    {
        var document = await GetLyricsAsync(title, artist, cancellationToken, duration, album);
        return document.SyncedLines;
    }

    private static LyricsDocument ParseDocument(JsonElement item)
    {
        if (TryGetString(item, "syncedLyrics", out var syncedText))
        {
            var syncedLines = LrcParser.Parse(syncedText);
            if (syncedLines.Count > 0)
                return LyricsDocument.FromSynced(syncedLines);
        }

        if (TryGetString(item, "plainLyrics", out var plainText))
        {
            var plainLines = PlainLyricsParser.Parse(plainText);
            if (plainLines.Count > 0)
                return LyricsDocument.FromPlain(plainLines);
        }

        return LyricsDocument.Empty;
    }

    private static bool TryGetString(JsonElement item, string propertyName, out string value)
    {
        value = string.Empty;
        return item.ValueKind == JsonValueKind.Object &&
               item.TryGetProperty(propertyName, out var property) &&
               property.ValueKind == JsonValueKind.String &&
               !string.IsNullOrWhiteSpace(value = property.GetString() ?? string.Empty);
    }

    private static string BuildCacheKey(string title, string artist, string album, TimeSpan? duration)
        => string.Join("\u001f", new[]
        {
            title.Trim(), artist.Trim(), album.Trim(),
            duration is { TotalSeconds: > 0 } value
                ? ((int)Math.Round(value.TotalSeconds, MidpointRounding.AwayFromZero)).ToString()
                : string.Empty
        });

    private static void StoreCache(string key, LyricsDocument document)
    {
        var now = DateTimeOffset.UtcNow;
        var hasLyrics = document.Kind != LyricsKind.None;
        var ttl = hasLyrics ? TimeSpan.FromMinutes(15) : TimeSpan.FromMinutes(2);
        Cache[key] = new CacheEntry(now, now.Add(ttl), document);

        if (Cache.Count <= MaximumCacheEntries) return;
        foreach (var expired in Cache.Where(pair => pair.Value.ExpiresAtUtc <= now).ToArray())
            Cache.TryRemove(expired.Key, out _);

        var excess = Cache.Count - MaximumCacheEntries;
        if (excess <= 0) return;
        foreach (var oldest in Cache.OrderBy(pair => pair.Value.CachedAtUtc).Take(excess).ToArray())
            Cache.TryRemove(oldest.Key, out _);
    }

    private sealed record SearchCandidate(string SyncedLyrics, string PlainLyrics, double? Duration);

    private static async Task<LyricsDocument> SearchFallbackAsync(
        string title,
        string artist,
        string album,
        TimeSpan? duration,
        CancellationToken cancellationToken)
    {
        var query = Uri.EscapeDataString($"{title} {artist} {album}".Trim());
        var url = $"https://lrclib.net/api/search?q={query}";
        using var response = await SendWithSingleRetryAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return LyricsDocument.Empty;

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (json.RootElement.ValueKind != JsonValueKind.Array)
            return LyricsDocument.Empty;

        var candidates = json.RootElement.EnumerateArray()
            .Select(item => new SearchCandidate(
                TryGetString(item, "syncedLyrics", out var synced) ? synced : string.Empty,
                TryGetString(item, "plainLyrics", out var plain) ? plain : string.Empty,
                item.TryGetProperty("duration", out var seconds) && seconds.TryGetDouble(out var value)
                    ? value : (double?)null))
            .Where(candidate => candidate.SyncedLyrics.Length > 0 || candidate.PlainLyrics.Length > 0)
            .ToArray();

        if (candidates.Length == 0)
            return LyricsDocument.Empty;

        SearchCandidate? selected;
        if (duration is { TotalSeconds: > 0 } requested)
        {
            selected = candidates
                .Where(candidate => candidate.Duration.HasValue &&
                    Math.Abs(candidate.Duration.Value - requested.TotalSeconds) <= 3d)
                .OrderBy(candidate => Math.Abs(candidate.Duration!.Value - requested.TotalSeconds))
                .FirstOrDefault();
        }
        else
        {
            selected = candidates[0];
        }

        if (selected is null)
            return LyricsDocument.Empty;

        if (selected.SyncedLyrics.Length > 0)
        {
            var syncedLines = LrcParser.Parse(selected.SyncedLyrics);
            if (syncedLines.Count > 0)
                return LyricsDocument.FromSynced(syncedLines);
        }

        return LyricsDocument.FromPlain(PlainLyricsParser.Parse(selected.PlainLyrics));
    }

    private static async Task<HttpResponseMessage> SendWithSingleRetryAsync(string url, CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                var response = await Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (attempt == 0 && (int)response.StatusCode >= 500)
                {
                    response.Dispose();
                    await Task.Delay(TimeSpan.FromMilliseconds(350), cancellationToken);
                    continue;
                }
                return response;
            }
            catch (HttpRequestException) when (attempt == 0)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(350), cancellationToken);
            }
        }
    }
}
