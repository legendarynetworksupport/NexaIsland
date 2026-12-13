using System.Net.Http;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using NexaIsland.Integrations.Common;
#if NEXA_SPOTIFY_BUSINESS_APPROVED
using NexaIsland.Integrations.Spotify;
#endif
using NexaIsland.Integrations.YouTube;
using NexaIsland.Services;

namespace NexaIsland.Integrations;

public partial class MusicIntegrationsWindow : Window
{
    private const string SpotifyClientIdTarget = "NexaIsland/Spotify/ClientId";
    private const string YouTubeApiKeyTarget = "NexaIsland/YouTube/DataApiKey";
    private readonly WindowsCredentialStore _credentialStore = new();
#if NEXA_SPOTIFY_BUSINESS_APPROVED
    private readonly SpotifyIntegrationService _spotify;
#endif
    private readonly MediaSessionService _windowsMedia = new();
    private readonly DispatcherTimer _refreshTimer;
    private readonly ObservableCollection<MusicSearchResult> _spotifyResults = [];
    private readonly ObservableCollection<MusicSearchResult> _youtubeResults = [];
    private YouTubeDataService? _youtube;
#if NEXA_SPOTIFY_BUSINESS_APPROVED
    private MusicPlaybackState? _spotifyPlayback;
#endif
    private bool _closing;

    public MusicIntegrationsWindow()
    {
        InitializeComponent();
#if NEXA_SPOTIFY_BUSINESS_APPROVED
        _spotify = new SpotifyIntegrationService();
        SpotifyIntegrationPanel.Visibility = Visibility.Visible;
        SpotifyBusinessNotice.Visibility = Visibility.Collapsed;
#else
        SpotifyIntegrationPanel.Visibility = Visibility.Collapsed;
        SpotifyBusinessNotice.Visibility = Visibility.Visible;
#endif
        SpotifyResults.ItemsSource = _spotifyResults;
        YouTubeResults.ItemsSource = _youtubeResults;
        _windowsMedia.Changed += WindowsMedia_Changed;
        _refreshTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(8)
        };
#if NEXA_SPOTIFY_BUSINESS_APPROVED
        _refreshTimer.Tick += async (_, _) => await RefreshSpotifyAsync();
#endif
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
#if NEXA_SPOTIFY_BUSINESS_APPROVED
            SpotifyClientIdBox.Text = _credentialStore.Read(SpotifyClientIdTarget) ?? "";
#endif
            YouTubeApiKeyBox.Password = _credentialStore.Read(YouTubeApiKeyTarget) ?? "";
            ConfigureYouTubeService();
            await _windowsMedia.StartAsync();
            UpdateWindowsMediaStatus();
#if NEXA_SPOTIFY_BUSINESS_APPROVED
            if (_spotify is { IsConnected: true })
            {
                SpotifyStatus.Text = "Spotify token đã lưu an toàn. Đang kiểm tra phiên phát…";
                await RefreshSpotifyAsync();
                _refreshTimer.Start();
            }
#endif
            OverallStatus.Text = "Đã sẵn sàng";
        }
        catch (Exception ex)
        {
            OverallStatus.Text = "Một số provider chưa sẵn sàng";
            SpotifyStatus.Text = "Không thể khởi tạo: " + ex.Message;
            CrashLogger.Write("MusicIntegrations", ex, "Music integration window initialization failed.");
        }
    }

    private async void SpotifyConnect_Click(object sender, RoutedEventArgs e)
    {
#if NEXA_SPOTIFY_BUSINESS_APPROVED
        var spotify = _spotify;
        if (spotify is null) return;
        try
        {
            var clientId = SpotifyClientIdBox.Text.Trim();
            if (clientId.Length == 0)
            {
                SpotifyStatus.Text = "Nhập Spotify Client ID trước.";
                return;
            }
            _credentialStore.Write(SpotifyClientIdTarget, clientId);
            SpotifyStatus.Text = "Đang mở trình duyệt để bạn cấp quyền Spotify…";
            await spotify.AuthorizeAsync(clientId);
            SpotifyStatus.Text = "Đã kết nối Spotify. Lệnh phát sẽ điều khiển thiết bị Spotify đang hoạt động.";
            await RefreshSpotifyAsync();
            _refreshTimer.Start();
        }
        catch (OperationCanceledException)
        {
            SpotifyStatus.Text = "Đã hủy hoặc hết thời gian chờ xác thực Spotify.";
        }
        catch (Exception ex)
        {
            SpotifyStatus.Text = "Kết nối Spotify thất bại: " + ex.Message;
            CrashLogger.Write("Spotify", ex, "Spotify OAuth connection failed.");
        }
    
#else
        await Task.CompletedTask;
#endif
}

    private void SpotifyDisconnect_Click(object sender, RoutedEventArgs e)
    {
#if NEXA_SPOTIFY_BUSINESS_APPROVED
        var spotify = _spotify;
        if (spotify is null) return;
        try
        {
            _refreshTimer.Stop();
            spotify.Disconnect();
            SpotifyTrack.Text = "Chưa có phiên phát";
            SpotifyArtist.Text = "";
            SpotifyStatus.Text = "Đã xóa token Spotify khỏi Windows Credential Manager.";
        }
        catch (Exception ex) { SpotifyStatus.Text = "Không thể ngắt kết nối: " + ex.Message; }
    
#else
        // Spotify Web API is not enabled in the public build.
#endif
}

    private async Task RefreshSpotifyAsync()
    {
#if NEXA_SPOTIFY_BUSINESS_APPROVED
        var spotify = _spotify;
        if (_closing || spotify is null || !spotify.IsConnected) return;
        try
        {
            _spotifyPlayback = await spotify.GetPlaybackAsync();
            if (_spotifyPlayback?.Track is { } track)
            {
                SpotifyTrack.Text = track.Title;
                SpotifyArtist.Text = track.Artist + (_spotifyPlayback.IsPlaying ? " · Đang phát" : " · Đã tạm dừng");
                SpotifyStatus.Text = "Đã kết nối · thiết bị Spotify đang hoạt động";
            }
            else
            {
                SpotifyTrack.Text = "Không có bài hát đang phát";
                SpotifyArtist.Text = "";
                SpotifyStatus.Text = "Đã kết nối · Mở Spotify và bắt đầu phát trên một thiết bị.";
            }
        }
        catch (Exception ex)
        {
            SpotifyStatus.Text = "Spotify: " + ex.Message;
            if (ex is HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized })
                SpotifyStatus.Text += " Hãy kết nối lại tài khoản.";
        }
    
#else
        await Task.CompletedTask;
#endif
}

    private async void SpotifyToggle_Click(object sender, RoutedEventArgs e)
    {
#if NEXA_SPOTIFY_BUSINESS_APPROVED
        var spotify = _spotify;
        if (spotify is null) return;
        try
        {
            if (_spotifyPlayback?.IsPlaying == true) await spotify.PauseAsync();
            else await spotify.ResumeAsync();
            await RefreshSpotifyAsync();
        }
        catch (Exception ex) { SpotifyStatus.Text = "Không điều khiển được Spotify: " + ex.Message; }
    
#else
        await Task.CompletedTask;
#endif
}

    private async void SpotifyNext_Click(object sender, RoutedEventArgs e)
    {
#if NEXA_SPOTIFY_BUSINESS_APPROVED
        var spotify = _spotify;
        if (spotify is null) return;
        try { await spotify.NextAsync(); await RefreshSpotifyAsync(); }
        catch (Exception ex) { SpotifyStatus.Text = ex.Message; }
    
#else
        await Task.CompletedTask;
#endif
}

    private async void SpotifyPrevious_Click(object sender, RoutedEventArgs e)
    {
#if NEXA_SPOTIFY_BUSINESS_APPROVED
        var spotify = _spotify;
        if (spotify is null) return;
        try { await spotify.PreviousAsync(); await RefreshSpotifyAsync(); }
        catch (Exception ex) { SpotifyStatus.Text = ex.Message; }
    
#else
        await Task.CompletedTask;
#endif
}

    private async void SpotifySearch_Click(object sender, RoutedEventArgs e)
    {
#if NEXA_SPOTIFY_BUSINESS_APPROVED
        var spotify = _spotify;
        if (spotify is null) return;
        try
        {
            if (!spotify.IsConnected) { SpotifyStatus.Text = "Kết nối Spotify trước khi tìm kiếm."; return; }
            _spotifyResults.Clear();
            var results = await spotify.SearchTracksAsync(SpotifySearchBox.Text);
            foreach (var result in results) _spotifyResults.Add(result);
            SpotifyStatus.Text = $"Có {results.Count} kết quả Spotify.";
        }
        catch (Exception ex) { SpotifyStatus.Text = "Spotify search: " + ex.Message; }
    
#else
        await Task.CompletedTask;
#endif
}

    private async void SpotifyPlaySelected_Click(object sender, RoutedEventArgs e)
    {
#if NEXA_SPOTIFY_BUSINESS_APPROVED
        var spotify = _spotify;
        if (spotify is null || SpotifyResults.SelectedItem is not MusicSearchResult selected) return;
        try
        {
            await spotify.StartTrackAsync("spotify:track:" + selected.Id);
            await RefreshSpotifyAsync();
        }
        catch (Exception ex) { SpotifyStatus.Text = "Không thể phát bài đã chọn: " + ex.Message; }
    
#else
        await Task.CompletedTask;
#endif
}

    private void SaveYouTubeKey_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var key = YouTubeApiKeyBox.Password.Trim();
            if (key.Length == 0)
            {
                _credentialStore.Delete(YouTubeApiKeyTarget);
                _youtube?.Dispose();
                _youtube = null;
                YouTubeApiKeyBox.Password = "";
                YouTubeStatus.Text = "Đã xóa API key.";
                return;
            }
            _credentialStore.Write(YouTubeApiKeyTarget, key);
            ConfigureYouTubeService();
            YouTubeStatus.Text = "Đã lưu API key trong Windows Credential Manager.";
        }
        catch (Exception ex) { YouTubeStatus.Text = "Không lưu được API key: " + ex.Message; }
    }

    private void ConfigureYouTubeService()
    {
        var key = _credentialStore.Read(YouTubeApiKeyTarget);
        _youtube?.Dispose();
        _youtube = string.IsNullOrWhiteSpace(key) ? null : new YouTubeDataService(key);
        if (_youtube is null) YouTubeStatus.Text = "Chưa cấu hình YouTube Data API key.";
    }

    private async void YouTubeSearch_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_youtube is null) { YouTubeStatus.Text = "Nhập API key rồi chọn Save API key."; return; }
            _youtubeResults.Clear();
            var results = await _youtube.SearchVideosAsync(YouTubeSearchBox.Text);
            foreach (var result in results) _youtubeResults.Add(result);
            var verifiedEmbeds = results.Count(result => result.IsEmbeddable is true && result.IsMadeForKids is false);
            var browserFallbacks = results.Count - verifiedEmbeds;
            YouTubeStatus.Text = $"Có {results.Count} video. {verifiedEmbeds} video đủ điều kiện nhúng; {browserFallbacks} video sẽ mở trên YouTube để tuân thủ chính sách.";
        }
        catch (Exception ex) { YouTubeStatus.Text = "YouTube search: " + ex.Message; }
    }

    private async void YouTubePlaySelected_Click(object sender, RoutedEventArgs e)
    {
        if (YouTubeResults.SelectedItem is not MusicSearchResult selected) return;
        try
        {
            if (selected.IsMadeForKids is not false || selected.IsEmbeddable is not true)
            {
                YouTubePlayer.StopPlayback();
                YouTubeStatus.Text = selected.IsMadeForKids is true
                    ? "Video được đánh dấu Made for Kids. Nexa không nhúng video này; đang mở trên YouTube."
                    : "Chưa xác minh được quyền nhúng video. Đang mở trực tiếp trên YouTube.";
                Process.Start(new ProcessStartInfo(selected.WebUrl.ToString()) { UseShellExecute = true });
                return;
            }

            await YouTubePlayer.PlayVideoAsync(selected.Id, selected.IsEmbeddable.Value, selected.IsMadeForKids.Value);
            YouTubeStatus.Text = "Đang mở trình phát YouTube chính thức.";
        }
        catch (Exception ex) { YouTubeStatus.Text = "Không thể mở player: " + ex.Message; }
    }

    private void OpenYouTubeMusic_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("https://music.youtube.com/") { UseShellExecute = true });

    private void WindowsMedia_Changed(object? sender, MediaSnapshot e)
    {
        if (_closing) return;
        _ = Dispatcher.BeginInvoke(new Action(UpdateWindowsMediaStatus));
    }

    private void UpdateWindowsMediaStatus()
    {
        var media = _windowsMedia.Current;
        WindowsMediaStatus.Text = media.Title == "Chưa có nội dung đang phát"
            ? "Chưa phát nội dung nào trong Windows Media Session."
            : $"{media.Title} — {media.Artist}\nNguồn: {media.Source}\nTrạng thái: {(media.IsPlaying ? "Đang phát" : "Tạm dừng")}";
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        YouTubePlayer.StopPlayback();
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == System.Windows.WindowState.Minimized)
        {
            YouTubePlayer.StopPlayback();
            YouTubeStatus.Text = "Đã dừng video vì cửa sổ bị thu nhỏ. Mở lại và nhấn phát để tiếp tục.";
        }
    }

    private void Window_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsVisible)
            YouTubePlayer.StopPlayback();
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _closing = true;
        YouTubePlayer.StopPlayback();
        _refreshTimer.Stop();
        _windowsMedia.Changed -= WindowsMedia_Changed;
        _windowsMedia.Dispose();
        _youtube?.Dispose();
#if NEXA_SPOTIFY_BUSINESS_APPROVED
        _spotify.Dispose();
#endif
    }
}
