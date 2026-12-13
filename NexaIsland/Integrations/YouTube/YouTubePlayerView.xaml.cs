using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

namespace NexaIsland.Integrations.YouTube;

/// <summary>
/// Official YouTube embedded player. The player remains visible at the required minimum
/// viewport size and retains YouTube's own controls, branding and advertising.
/// </summary>
public partial class YouTubePlayerView : System.Windows.Controls.UserControl
{
    private const string AppReferrer = "https://github.com/legendarynetworksupport/NexaIsland/";
    private static readonly Regex VideoIdPattern = new("^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);
    private string? _pendingVideoId;
    private bool _initialized;

    public YouTubePlayerView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        Player.CoreWebView2InitializationCompleted += OnInitializationCompleted;
    }

    public async Task PlayVideoAsync(string videoId, bool isEmbeddable, bool? isMadeForKids)
    {
        if (!VideoIdPattern.IsMatch(videoId))
            throw new ArgumentException("YouTube video ID is invalid.", nameof(videoId));
        if (!isEmbeddable || isMadeForKids is not false)
            throw new InvalidOperationException("This video has not passed YouTube's embed eligibility checks.");

        _pendingVideoId = videoId;
        if (!_initialized)
        {
            await Player.EnsureCoreWebView2Async();
            return;
        }
        NavigateToVideo(videoId);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try { await Player.EnsureCoreWebView2Async(); }
        catch (Exception ex) { NexaIsland.Services.CrashLogger.Write("YouTube", ex, "WebView2 could not initialize. Install or repair Microsoft Edge WebView2 Runtime."); }
    }

    private void OnInitializationCompleted(object? sender, CoreWebView2InitializationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
        {
            NexaIsland.Services.CrashLogger.Write("YouTube", e.InitializationException ?? new InvalidOperationException("WebView2 initialization failed."),
                "Official YouTube embedded playback is unavailable.");
            return;
        }

        _initialized = true;
        var core = Player.CoreWebView2;
        core.Settings.AreDevToolsEnabled = false;
        core.AddWebResourceRequestedFilter("https://www.youtube.com/*", CoreWebView2WebResourceContext.All);
        core.AddWebResourceRequestedFilter("https://www.youtube-nocookie.com/*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += (_, args) =>
        {
            // YouTube requires an identifiable HTTP Referer for desktop WebView clients.
            args.Request.Headers.SetHeader("Referer", AppReferrer);
        };

        if (!string.IsNullOrWhiteSpace(_pendingVideoId))
            NavigateToVideo(_pendingVideoId);
    }

    private void NavigateToVideo(string videoId)
    {
        var html = $$"""
            <!doctype html>
            <html lang="en">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <meta name="referrer" content="strict-origin-when-cross-origin">
              <style>
                html, body { margin:0; width:100%; height:100%; background:#101010; overflow:hidden; }
                iframe { display:block; width:100%; height:100%; border:0; }
              </style>
            </head>
            <body>
              <iframe
                src="https://www.youtube.com/embed/{{Uri.EscapeDataString(videoId)}}?autoplay=0&controls=1&playsinline=1&rel=0"
                title="YouTube video player"
                allow="accelerometer; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share"
                referrerpolicy="strict-origin-when-cross-origin"
                allowfullscreen>
              </iframe>
            </body>
            </html>
            """;
        Player.NavigateToString(html);
    }

    /// <summary>
    /// Stops and removes the iframe when its host window is hidden or minimized.
    /// This prevents an embedded player from continuing as a background player.
    /// </summary>
    public void StopPlayback()
    {
        _pendingVideoId = null;
        try
        {
            if (Player.CoreWebView2 is { } core)
                core.Navigate("about:blank");
        }
        catch (Exception ex)
        {
            NexaIsland.Services.CrashLogger.Write("YouTube", ex, "Could not stop the embedded player.");
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => StopPlayback();
}
