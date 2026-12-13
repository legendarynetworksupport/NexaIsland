using System.IO;
using System.Net.Http;
using System.Net;
using System.Text.Json;
using NexaIsland.Integrations.Common;

namespace NexaIsland.Integrations.YouTube;

/// <summary>
/// Searches public YouTube videos through the official Data API v3.
/// API keys are supplied by the user or a trusted deployment configuration; none is embedded.
/// </summary>
public sealed class YouTubeDataService : IDisposable
{
    private const int MaximumResponseBytes = 2 * 1024 * 1024;
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private DateTimeOffset _cacheExpiresUtc;
    private string _cachedQuery = "";
    private IReadOnlyList<MusicSearchResult> _cachedResults = [];

    public YouTubeDataService(string apiKey, HttpClient? httpClient = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        if (apiKey.Length > 256 || apiKey.Any(char.IsControl))
            throw new ArgumentException("YouTube API key is invalid.", nameof(apiKey));
        _apiKey = apiKey;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
    }

    public async Task<IReadOnlyList<MusicSearchResult>> SearchVideosAsync(
        string query, int maximumResults = 10, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        query = query.Trim();
        if (query.Length > 200) throw new ArgumentOutOfRangeException(nameof(query), "Search query is too long.");
        maximumResults = Math.Clamp(maximumResults, 1, 10);

        if (string.Equals(_cachedQuery, query, StringComparison.OrdinalIgnoreCase) &&
            _cacheExpiresUtc > DateTimeOffset.UtcNow)
            return _cachedResults.Take(maximumResults).ToArray();

        var url = "https://www.googleapis.com/youtube/v3/search?part=snippet&type=video&videoEmbeddable=true&safeSearch=moderate&maxResults=" +
                  maximumResults + "&q=" + Uri.EscapeDataString(query) + "&key=" + Uri.EscapeDataString(_apiKey);
        using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.Forbidden)
            throw new HttpRequestException("YouTube API denied this request. Check the API key, enabled API and daily quota.", null, response.StatusCode);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"YouTube Data API returned HTTP {(int)response.StatusCode}.", null, response.StatusCode);
        if (response.Content.Headers.ContentLength > MaximumResponseBytes)
            throw new InvalidDataException("YouTube response exceeded the 2 MiB safety limit.");

        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await source.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > MaximumResponseBytes)
                throw new InvalidDataException("YouTube response exceeded the 2 MiB safety limit.");
            buffer.Write(chunk, 0, read);
        }
        buffer.Position = 0;
        using var document = await JsonDocument.ParseAsync(buffer, new JsonDocumentOptions { MaxDepth = 24 }, cancellationToken).ConfigureAwait(false);
        var results = new List<MusicSearchResult>();
        if (document.RootElement.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in items.EnumerateArray())
            {
                if (!item.TryGetProperty("id", out var idNode) || !idNode.TryGetProperty("videoId", out var videoNode)) continue;
                var id = videoNode.GetString();
                if (string.IsNullOrWhiteSpace(id) || id.Length > 64) continue;
                var snippet = item.GetProperty("snippet");
                var title = ReadString(snippet, "title", 300);
                var channel = ReadString(snippet, "channelTitle", 200);
                Uri? thumbnail = null;
                if (snippet.TryGetProperty("thumbnails", out var thumbs) &&
                    thumbs.TryGetProperty("medium", out var medium))
                    Uri.TryCreate(ReadString(medium, "url", 2048), UriKind.Absolute, out thumbnail);
                if (thumbnail is not null && thumbnail.Scheme != Uri.UriSchemeHttps) thumbnail = null;
                results.Add(new MusicSearchResult(id, title, channel, thumbnail,
                    new Uri("https://www.youtube.com/watch?v=" + Uri.EscapeDataString(id))));
            }
        }
        // YouTube requires the client to check every embedded video's Made for Kids
        // status through videos.list (part=id,status). Unknown/omitted status is not
        // considered safe for an in-app embed and falls back to the browser.
        results = await AddVideoPolicyStatusAsync(results, cancellationToken).ConfigureAwait(false);

        _cachedQuery = query;
        _cachedResults = results;
        _cacheExpiresUtc = DateTimeOffset.UtcNow.AddSeconds(30);
        return results;
    }

    private async Task<List<MusicSearchResult>> AddVideoPolicyStatusAsync(
        List<MusicSearchResult> results, CancellationToken cancellationToken)
    {
        if (results.Count == 0) return results;

        var ids = string.Join(",", results.Select(result => Uri.EscapeDataString(result.Id)));
        var url = "https://www.googleapis.com/youtube/v3/videos?part=id,status&id=" + ids +
                  "&key=" + Uri.EscapeDataString(_apiKey);
        using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"YouTube videos.list returned HTTP {(int)response.StatusCode} while checking embed policy.", null, response.StatusCode);
        if (response.Content.Headers.ContentLength > MaximumResponseBytes)
            throw new InvalidDataException("YouTube videos.list response exceeded the 2 MiB safety limit.");

        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await source.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > MaximumResponseBytes)
                throw new InvalidDataException("YouTube videos.list response exceeded the 2 MiB safety limit.");
            buffer.Write(chunk, 0, read);
        }
        buffer.Position = 0;
        using var document = await JsonDocument.ParseAsync(
            buffer, new JsonDocumentOptions { MaxDepth = 24 }, cancellationToken).ConfigureAwait(false);

        var policyById = new Dictionary<string, (bool? MadeForKids, bool? Embeddable)>(StringComparer.Ordinal);
        if (document.RootElement.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in items.EnumerateArray())
            {
                var id = ReadString(item, "id", 64);
                if (id.Length == 0 || !item.TryGetProperty("status", out var status) ||
                    status.ValueKind != JsonValueKind.Object)
                    continue;

                bool? madeForKids = status.TryGetProperty("madeForKids", out var madeForKidsNode) &&
                                    madeForKidsNode.ValueKind is JsonValueKind.True or JsonValueKind.False
                    ? madeForKidsNode.GetBoolean() : null;
                bool? embeddable = status.TryGetProperty("embeddable", out var embeddableNode) &&
                                   embeddableNode.ValueKind is JsonValueKind.True or JsonValueKind.False
                    ? embeddableNode.GetBoolean() : null;
                policyById[id] = (madeForKids, embeddable);
            }
        }

        return results.Select(result =>
        {
            if (!policyById.TryGetValue(result.Id, out var policy))
                return result with { IsMadeForKids = null, IsEmbeddable = false };

            return result with
            {
                IsMadeForKids = policy.MadeForKids,
                IsEmbeddable = policy.Embeddable
            };
        }).ToList();
    }

    private static string ReadString(JsonElement element, string name, int maxLength) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? (value.GetString() ?? "")[..Math.Min((value.GetString() ?? "").Length, maxLength)]
            : "";

    public void Dispose() => _http.Dispose();
}
