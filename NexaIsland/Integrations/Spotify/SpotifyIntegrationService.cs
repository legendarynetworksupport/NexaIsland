using System.IO;
using System.Net.Http;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Globalization;
using NexaIsland.Integrations.Common;

namespace NexaIsland.Integrations.Spotify;

/// <summary>
/// Spotify Web API integration for desktop builds. Uses Authorization Code + PKCE;
/// no Client Secret is accepted or embedded. Playback commands control Spotify's active device.
/// </summary>
public sealed class SpotifyIntegrationService : IMusicProvider, IDisposable
{
    private const string TokenTarget = "NexaIsland/Spotify/OAuthTokens";
    private const int CallbackPort = 43821;
    private const string RedirectUri = "http://127.0.0.1:43821/callback";
    private static readonly string[] Scopes =
    [
        "user-read-currently-playing",
        "user-read-playback-state",
        "user-modify-playback-state"
    ];

    private readonly HttpClient _http;
    private readonly WindowsCredentialStore _credentials;
    private readonly SemaphoreSlim _tokenGate = new(1, 1);
    private SpotifyTokens? _tokens;
    private bool _disposed;

    public SpotifyIntegrationService(HttpClient? httpClient = null, WindowsCredentialStore? credentials = null)
    {
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _credentials = credentials ?? new WindowsCredentialStore();
        LoadTokens();
    }

    public MusicProviderKind Kind => MusicProviderKind.Spotify;
    public bool IsConnected => _tokens is not null;

    public async Task AuthorizeAsync(string clientId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        if (clientId.Length > 128 || clientId.Any(char.IsWhiteSpace))
            throw new ArgumentException("Spotify Client ID is invalid.", nameof(clientId));

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(64));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var state = Base64Url(RandomNumberGenerator.GetBytes(32));

        using var listener = new TcpListener(IPAddress.Loopback, CallbackPort);
        listener.Start(1);
        var authorize = new UriBuilder("https://accounts.spotify.com/authorize")
        {
            Query = "client_id=" + Uri.EscapeDataString(clientId) +
                    "&response_type=code&redirect_uri=" + Uri.EscapeDataString(RedirectUri) +
                    "&scope=" + Uri.EscapeDataString(string.Join(' ', Scopes)) +
                    "&state=" + Uri.EscapeDataString(state) +
                    "&code_challenge_method=S256&code_challenge=" + Uri.EscapeDataString(challenge)
        }.Uri;

        Process.Start(new ProcessStartInfo(authorize.ToString()) { UseShellExecute = true });
        var callback = await ReceiveCallbackAsync(listener, timeout.Token).ConfigureAwait(false);
        if (!string.Equals(callback.State, state, StringComparison.Ordinal))
            throw new InvalidDataException("Spotify OAuth state validation failed.");
        if (!string.IsNullOrEmpty(callback.Error))
            throw new InvalidOperationException("Spotify authorization was not granted: " + callback.Error);
        if (string.IsNullOrWhiteSpace(callback.Code))
            throw new InvalidDataException("Spotify did not return an authorization code.");

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://accounts.spotify.com/api/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = clientId,
                ["grant_type"] = "authorization_code",
                ["code"] = callback.Code,
                ["redirect_uri"] = RedirectUri,
                ["code_verifier"] = verifier
            })
        };
        using var response = await _http.SendAsync(request, timeout.Token).ConfigureAwait(false);
        await EnsureSuccessAsync(response, timeout.Token).ConfigureAwait(false);
        var payload = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
        var token = JsonSerializer.Deserialize<TokenResponse>(payload) ?? throw new InvalidDataException("Spotify token response was empty.");
        if (string.IsNullOrWhiteSpace(token.AccessToken) || string.IsNullOrWhiteSpace(token.RefreshToken))
            throw new InvalidDataException("Spotify token response did not contain the required tokens.");

        _tokens = new SpotifyTokens(clientId, token.AccessToken, token.RefreshToken,
            DateTimeOffset.UtcNow.AddSeconds(Math.Clamp(token.ExpiresIn, 60, 86400)));
        SaveTokens();
    }

    public async Task<MusicPlaybackState?> GetPlaybackAsync(CancellationToken cancellationToken = default)
    {
        using var response = await SendApiAsync(HttpMethod.Get, "me/player/currently-playing", null, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NoContent) return null;
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        var root = json.RootElement;
        if (!root.TryGetProperty("item", out var item) || item.ValueKind != JsonValueKind.Object) return null;

        var title = GetString(item, "name");
        var artist = item.TryGetProperty("artists", out var artists) && artists.ValueKind == JsonValueKind.Array
            ? string.Join(", ", artists.EnumerateArray().Select(a => GetString(a, "name")).Where(x => x.Length > 0))
            : "";
        var album = item.TryGetProperty("album", out var albumNode) ? GetString(albumNode, "name") : "";
        Uri? artwork = null;
        if (item.TryGetProperty("album", out albumNode) && albumNode.TryGetProperty("images", out var images) &&
            images.ValueKind == JsonValueKind.Array && images.GetArrayLength() > 0)
            Uri.TryCreate(GetString(images[0], "url"), UriKind.Absolute, out artwork);
        Uri? web = null;
        if (item.TryGetProperty("external_urls", out var external))
            Uri.TryCreate(GetString(external, "spotify"), UriKind.Absolute, out web);
        var duration = item.TryGetProperty("duration_ms", out var ms) && ms.TryGetInt64(out var durationMs)
            ? TimeSpan.FromMilliseconds(Math.Clamp(durationMs, 0, 86_400_000)) : (TimeSpan?)null;
        var position = root.TryGetProperty("progress_ms", out var progress) && progress.TryGetInt64(out var progressMs)
            ? TimeSpan.FromMilliseconds(Math.Clamp(progressMs, 0, 86_400_000)) : (TimeSpan?)null;
        var playing = root.TryGetProperty("is_playing", out var isPlaying) && isPlaying.ValueKind == JsonValueKind.True;
        var track = new MusicTrack("spotify", title, artist, album, artwork, web, duration, playing);
        return new MusicPlaybackState(Kind, track, position, playing);
    }

    public async Task<IReadOnlyList<MusicSearchResult>> SearchTracksAsync(
        string query, int limit = 10, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        query = query.Trim();
        if (query.Length > 200) throw new ArgumentOutOfRangeException(nameof(query));
        limit = Math.Clamp(limit, 1, 10);
        var path = "search?type=track&limit=" + limit.ToString(CultureInfo.InvariantCulture) +
                   "&q=" + Uri.EscapeDataString(query);
        using var response = await SendApiAsync(HttpMethod.Get, path, null, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var json = await JsonDocument.ParseAsync(stream, new JsonDocumentOptions { MaxDepth = 24 }, cancellationToken).ConfigureAwait(false);
        var results = new List<MusicSearchResult>();
        if (!json.RootElement.TryGetProperty("tracks", out var tracks) ||
            !tracks.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
            return results;

        foreach (var item in items.EnumerateArray())
        {
            var id = GetString(item, "id");
            var title = GetString(item, "name");
            if (id.Length == 0 || title.Length == 0) continue;
            var artist = item.TryGetProperty("artists", out var artists) && artists.ValueKind == JsonValueKind.Array
                ? string.Join(", ", artists.EnumerateArray().Select(a => GetString(a, "name")).Where(x => x.Length > 0))
                : "";
            Uri? artwork = null;
            if (item.TryGetProperty("album", out var album) && album.TryGetProperty("images", out var images) &&
                images.ValueKind == JsonValueKind.Array && images.GetArrayLength() > 0)
                Uri.TryCreate(GetString(images[0], "url"), UriKind.Absolute, out artwork);
            Uri? web = null;
            if (item.TryGetProperty("external_urls", out var external))
                Uri.TryCreate(GetString(external, "spotify"), UriKind.Absolute, out web);
            results.Add(new MusicSearchResult(id, title, artist, artwork, web ?? new Uri("https://open.spotify.com/track/" + id)));
        }
        return results;
    }

    public async Task StartTrackAsync(string trackUri, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(trackUri) || !trackUri.StartsWith("spotify:track:", StringComparison.Ordinal) ||
            trackUri.Length > 128 || trackUri.Any(char.IsWhiteSpace))
            throw new ArgumentException("Spotify track URI is invalid.", nameof(trackUri));
        using var content = new StringContent(JsonSerializer.Serialize(new { uris = new[] { trackUri } }),
            Encoding.UTF8, "application/json");
        using var response = await SendApiAsync(HttpMethod.Put, "me/player/play", content, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
    }

    public async Task SeekAsync(TimeSpan position, CancellationToken cancellationToken = default)
    {
        var milliseconds = Math.Clamp((long)position.TotalMilliseconds, 0, 86_400_000);
        using var response = await SendApiAsync(HttpMethod.Put,
            "me/player/seek?position_ms=" + milliseconds.ToString(CultureInfo.InvariantCulture),
            null, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
    }

    public Task PauseAsync(CancellationToken cancellationToken = default) => SendCommandAsync(HttpMethod.Put, "me/player/pause", cancellationToken);
    public Task ResumeAsync(CancellationToken cancellationToken = default) => SendCommandAsync(HttpMethod.Put, "me/player/play", cancellationToken);
    public Task NextAsync(CancellationToken cancellationToken = default) => SendCommandAsync(HttpMethod.Post, "me/player/next", cancellationToken);
    public Task PreviousAsync(CancellationToken cancellationToken = default) => SendCommandAsync(HttpMethod.Post, "me/player/previous", cancellationToken);

    public void Disconnect()
    {
        _credentials.Delete(TokenTarget);
        _tokens = null;
    }

    private async Task SendCommandAsync(HttpMethod method, string path, CancellationToken cancellationToken)
    {
        using var response = await SendApiAsync(method, path, null, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
    }

    private async Task<HttpResponseMessage> SendApiAsync(HttpMethod method, string path, HttpContent? content, CancellationToken cancellationToken)
    {
        var token = await GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);
        var body = content is null ? null : await content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        var contentHeaders = content?.Headers
            .Select(header => new KeyValuePair<string, string[]>(header.Key, header.Value.ToArray()))
            .ToArray() ?? [];

        using var request = new HttpRequestMessage(method, "https://api.spotify.com/v1/" + path)
        {
            Content = CreateContent(body, contentHeaders)
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
            return response;

        response.Dispose();
        await RefreshTokenAsync(cancellationToken, force: true).ConfigureAwait(false);
        using var retry = new HttpRequestMessage(method, "https://api.spotify.com/v1/" + path)
        {
            Content = CreateContent(body, contentHeaders)
        };
        retry.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _tokens!.AccessToken);
        return await _http.SendAsync(retry, cancellationToken).ConfigureAwait(false);
    }

    private static HttpContent? CreateContent(byte[]? body, IEnumerable<KeyValuePair<string, string[]>> headers)
    {
        if (body is null) return null;
        var content = new ByteArrayContent(body);
        foreach (var header in headers)
            content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        return content;
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (_tokens is null) throw new InvalidOperationException("Spotify is not connected. Connect an account first.");
        if (_tokens.ExpiresAtUtc <= DateTimeOffset.UtcNow.AddMinutes(2))
            await RefreshTokenAsync(cancellationToken).ConfigureAwait(false);
        return _tokens!.AccessToken;
    }

    private async Task RefreshTokenAsync(CancellationToken cancellationToken, bool force = false)
    {
        await _tokenGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_tokens is null) throw new InvalidOperationException("Spotify is not connected.");
            if (!force && _tokens.ExpiresAtUtc > DateTimeOffset.UtcNow.AddMinutes(2)) return;
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://accounts.spotify.com/api/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = _tokens.ClientId,
                    ["grant_type"] = "refresh_token",
                    ["refresh_token"] = _tokens.RefreshToken
                })
            };
            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
            var payload = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var token = JsonSerializer.Deserialize<TokenResponse>(payload) ?? throw new InvalidDataException("Spotify refresh response was empty.");
            if (string.IsNullOrWhiteSpace(token.AccessToken)) throw new InvalidDataException("Spotify refresh response did not contain an access token.");
            _tokens = _tokens with
            {
                AccessToken = token.AccessToken,
                RefreshToken = string.IsNullOrWhiteSpace(token.RefreshToken) ? _tokens.RefreshToken : token.RefreshToken,
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddSeconds(Math.Clamp(token.ExpiresIn, 60, 86400))
            };
            SaveTokens();
        }
        finally { _tokenGate.Release(); }
    }

    private void LoadTokens()
    {
        var json = _credentials.Read(TokenTarget);
        if (string.IsNullOrWhiteSpace(json)) return;
        try
        {
            var tokens = JsonSerializer.Deserialize<SpotifyTokens>(json);
            if (tokens is not null && !string.IsNullOrWhiteSpace(tokens.ClientId) &&
                !string.IsNullOrWhiteSpace(tokens.RefreshToken) && !string.IsNullOrWhiteSpace(tokens.AccessToken))
                _tokens = tokens;
        }
        catch (JsonException) { _credentials.Delete(TokenTarget); }
    }

    private void SaveTokens()
    {
        if (_tokens is not null)
            _credentials.Write(TokenTarget, JsonSerializer.Serialize(_tokens));
    }

    private static async Task<OAuthCallback> ReceiveCallbackAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        using var client = await listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, leaveOpen: true);
        var requestLine = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) ?? "";
        string? line;
        do { line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false); } while (!string.IsNullOrEmpty(line));
        var parts = requestLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var target = parts.Length > 1 ? parts[1] : "/";
        var uri = new Uri("http://127.0.0.1" + target);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        var body = "<!doctype html><meta charset=utf-8><title>NexaIsland</title><p>Spotify connection response received. You may return to NexaIsland.</p>";
        var bytes = Encoding.UTF8.GetBytes(body);
        var header = Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n");
        await stream.WriteAsync(header, cancellationToken).ConfigureAwait(false);
        await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
        return new OAuthCallback(query["code"], query["state"], query["error"]);
    }

    private static string GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;
        var status = (int)response.StatusCode;
        var retryAfter = response.Headers.RetryAfter?.Delta;
        var detail = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (detail.Length > 1024) detail = detail[..1024];
        var retryHint = status == 429 && retryAfter is not null ? $" Retry after {Math.Ceiling(retryAfter.Value.TotalSeconds)} seconds." : "";
        throw new HttpRequestException($"Spotify API returned HTTP {status}.{retryHint} {detail}", null, response.StatusCode);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _tokenGate.Dispose();
        _http.Dispose();
    }

    private sealed record OAuthCallback(string? Code, string? State, string? Error);
    private sealed record SpotifyTokens(string ClientId, string AccessToken, string RefreshToken, DateTimeOffset ExpiresAtUtc);
    private sealed class TokenResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = "";
        [System.Text.Json.Serialization.JsonPropertyName("refresh_token")]
        public string RefreshToken { get; set; } = "";
        [System.Text.Json.Serialization.JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }
}
