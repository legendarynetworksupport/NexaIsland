using System.Collections.Concurrent;
using System.Net.Http;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using NexaIsland.Core.Lyrics;

namespace NexaIsland.Services;

public sealed class LyricsService
{
    private sealed record CacheEntry(DateTimeOffset CachedAtUtc, DateTimeOffset ExpiresAtUtc, IReadOnlyList<LyricLine> Lines);
    private static readonly HttpClient Client = CreateClient();
    private static readonly ConcurrentDictionary<string, CacheEntry> Cache = new(StringComparer.OrdinalIgnoreCase);
    private const int MaximumCacheEntries = 64;

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("NexaIsland", AppVersion.Informational));
        return client;
    }

    public async Task<IReadOnlyList<LyricLine>> GetSyncedLyricsAsync(
        string title,
        string artist,
        CancellationToken cancellationToken = default,
        TimeSpan? duration = null,
        string album = "")
    {
        if (string.IsNullOrWhiteSpace(title)) return Array.Empty<LyricLine>();

        var cacheKey = BuildCacheKey(title, artist, album, duration);
        if (Cache.TryGetValue(cacheKey, out var cached))
        {
            if (cached.ExpiresAtUtc > DateTimeOffset.UtcNow)
                return cached.Lines;
            Cache.TryRemove(cacheKey, out _);
        }

        var getUrl = $"https://lrclib.net/api/get?track_name={Uri.EscapeDataString(title)}&artist_name={Uri.EscapeDataString(artist ?? string.Empty)}";
        if (!string.IsNullOrWhiteSpace(album))
            getUrl += $"&album_name={Uri.EscapeDataString(album)}";
        if (duration is { TotalSeconds: > 0 } trackDuration)
            getUrl += $"&duration={(int)Math.Round(trackDuration.TotalSeconds, MidpointRounding.AwayFromZero)}";

        IReadOnlyList<LyricLine> result;
        using var response = await SendWithSingleRetryAsync(getUrl, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            result = await SearchFallbackAsync(title, artist, album, duration, cancellationToken);
        }
        else
        {
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            result = json.RootElement.TryGetProperty("syncedLyrics", out var value) &&
                     value.ValueKind == JsonValueKind.String
                ? LrcParser.Parse(value.GetString())
                : Array.Empty<LyricLine>();
        }

        StoreCache(cacheKey, result);
        return result;
    }

    private static string BuildCacheKey(string title, string artist, string album, TimeSpan? duration)
        => string.Join("\u001f", new[]
        {
            title.Trim(), artist.Trim(), album.Trim(),
            duration is { TotalSeconds: > 0 } value
                ? ((int)Math.Round(value.TotalSeconds, MidpointRounding.AwayFromZero)).ToString()
                : string.Empty
        });

    private static void StoreCache(string key, IReadOnlyList<LyricLine> lines)
    {
        var now = DateTimeOffset.UtcNow;
        var ttl = lines.Count > 0 ? TimeSpan.FromMinutes(15) : TimeSpan.FromMinutes(2);
        Cache[key] = new CacheEntry(now, now.Add(ttl), lines.ToArray());

        if (Cache.Count <= MaximumCacheEntries) return;
        foreach (var expired in Cache.Where(pair => pair.Value.ExpiresAtUtc <= now).ToArray())
            Cache.TryRemove(expired.Key, out _);

        var excess = Cache.Count - MaximumCacheEntries;
        if (excess <= 0) return;
        foreach (var oldest in Cache.OrderBy(pair => pair.Value.CachedAtUtc).Take(excess).ToArray())
            Cache.TryRemove(oldest.Key, out _);
    }

    private static async Task<IReadOnlyList<LyricLine>> SearchFallbackAsync(    private static async Task<IReadOnlyList<LyricLine>> SearchFallbackAsync(
        string title,
        string artist,
        string album,
        TimeSpan? duration,
        CancellationToken cancellationToken)
    {
        var query = Uri.EscapeDataString($"{title} {artist} {album}".Trim());
        var url = $"https://lrclib.net/api/search?q={query}";
        using var response = await SendWithSingleRetryAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode) return Array.Empty<LyricLine>();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (json.RootElement.ValueKind != JsonValueKind.Array) return Array.Empty<LyricLine>();

        var candidates = json.RootElement.EnumerateArray()
            .Where(item => item.TryGetProperty("syncedLyrics", out var lyrics) && lyrics.ValueKind == JsonValueKind.String &&
                           !string.IsNullOrWhiteSpace(lyrics.GetString()))
            .Select(item => new
            {
                Lyrics = item.GetProperty("syncedLyrics").GetString()!,
                Duration = item.TryGetProperty("duration", out var seconds) && seconds.TryGetDouble(out var value)
                    ? value : (double?)null
            })
            .ToArray();

        if (candidates.Length == 0) return Array.Empty<LyricLine>();
        var selected = duration is { TotalSeconds: > 0 } requested
            ? candidates.OrderBy(candidate => candidate.Duration.HasValue
                ? Math.Abs(candidate.Duration.Value - requested.TotalSeconds)
                : double.MaxValue).FirstOrDefault(candidate => candidate.Duration.HasValue &&
                    Math.Abs(candidate.Duration.Value - requested.TotalSeconds) <= 3d)
            : candidates[0];

        return selected is null ? Array.Empty<LyricLine>() : LrcParser.Parse(selected.Lyrics);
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
