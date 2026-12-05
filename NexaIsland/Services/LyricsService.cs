using System.Net.Http;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using NexaIsland.Core.Lyrics;

namespace NexaIsland.Services;

public sealed class LyricsService
{
    private static readonly HttpClient Client = CreateClient();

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

        var getUrl = $"https://lrclib.net/api/get?track_name={Uri.EscapeDataString(title)}&artist_name={Uri.EscapeDataString(artist ?? string.Empty)}";
        if (!string.IsNullOrWhiteSpace(album))
            getUrl += $"&album_name={Uri.EscapeDataString(album)}";
        if (duration is { TotalSeconds: > 0 } trackDuration)
            getUrl += $"&duration={(int)Math.Round(trackDuration.TotalSeconds, MidpointRounding.AwayFromZero)}";

        using var response = await SendWithSingleRetryAsync(getUrl, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return await SearchFallbackAsync(title, artist, album, duration, cancellationToken);

        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (!json.RootElement.TryGetProperty("syncedLyrics", out var value) || value.ValueKind != JsonValueKind.String)
            return Array.Empty<LyricLine>();

        return LrcParser.Parse(value.GetString());
    }

    private static async Task<IReadOnlyList<LyricLine>> SearchFallbackAsync(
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
