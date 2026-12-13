using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using NexaIsland.Models;
using NexaIsland.Core.Models;
using NexaIsland.Core.Water;
using NexaIsland.Core.Lyrics;
using NexaIsland.Core.Focus;
using NexaIsland.Core.Tasks;
using NexaIsland.Core.Security;
using NexaIsland.Core.Shell;
using NexaIsland.Core.Themes;
using NexaIsland.Services;
using WinForms = System.Windows.Forms;
using DrawingIcon = System.Drawing.Icon;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using Color = System.Windows.Media.Color;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using DataFormats = System.Windows.DataFormats;
using DragDropEffects = System.Windows.DragDropEffects;
using DataObject = System.Windows.DataObject;
using MessageBox = System.Windows.MessageBox;
using WpfPoint = System.Windows.Point;
using WpfMouseEventArgs = System.Windows.Input.MouseEventArgs;
using WpfDragEventArgs = System.Windows.DragEventArgs;
using System.Net.Http;

namespace NexaIsland;

public partial class MainWindow : Window
{
    private readonly StateStore _store = new();
    private readonly IslandMotionService _motion;
    private readonly LyricsService _lyricsService = new();
    private readonly MediaSessionService _media = new();
    private readonly DispatcherTimer _expandTimer;
    private readonly DispatcherTimer _collapseTimer;
    private readonly DispatcherTimer _mediaProgressTimer;
    private readonly DispatcherTimer _notificationTimer;
    private readonly DispatcherTimer _focusTimer;
    private readonly DispatcherTimer _reminderTimer;
    private readonly DispatcherTimer _fullscreenTimer;
    private readonly DispatcherTimer _lyricsTimer;
    private readonly DispatcherTimer _systemTimer;
    private readonly DispatcherTimer _volumeApplyTimer;
    private WinForms.NotifyIcon? _tray;
    private IslandState _state = new();
    private bool _reallyExit;
    private bool _hiddenByUser;
    private bool _hiddenByFullscreen;
    private bool _expanded;
    private bool _lyricsLoading;
    private Guid? _editingTaskId;
    private string _loadedLyricsTrack = "";
    private IReadOnlyList<LyricLine> _lyricLines = Array.Empty<LyricLine>();

    private WpfPoint _shelfDragStart;
    private string _currentPage = "Music";
    private bool _updatingStartupCheck;
    private bool _loadingState;
    private bool _notificationActive;
    private bool _cleanedUp;
    private bool _updatingVolumeSlider;
    private bool _audioEndpointUnavailable;
    private int _previousLyricIndex = -1;
    private CancellationTokenSource? _lyricsCancellation;
    private string _requestedLyricsTrack = "";
    private HwndSource? _windowSource;
    private System.Windows.Media.Brush LyricNormalBrush => (System.Windows.Media.Brush)FindResource("SecondaryTextBrush");
    private System.Windows.Media.Brush LyricCurrentBrush => (System.Windows.Media.Brush)FindResource("AccentBrush");
    private bool _draggingFileOver;
    private int _modalDialogDepth;
    private IslandWindowSizes _windowSizes = IslandSizingPolicy.Calculate(1366, 728);

    public bool StartHidden { get; set; }

    public MainWindow()
    {
        InitializeComponent();
        _motion = new IslandMotionService(this, Shell, ExpandedArea, BrandMarkImage, CompactStatus, NavHost, NavigationIndicator);
        _expandTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(120) };
        _expandTimer.Tick += (_, _) => { _expandTimer.Stop(); SetExpanded(true); };
        _collapseTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(450) };
        _collapseTimer.Tick += (_, _) =>
        {
            _collapseTimer.Stop();
            if (ShouldDeferCollapse())
            {
                // Retry only while an active popup, capture or drag is preventing collapse.
                if (!_state.PinOpen && !_draggingFileOver && !IsMouseOver)
                    _collapseTimer.Start();
                return;
            }
            SetExpanded(false);
        };
        _mediaProgressTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
        _mediaProgressTimer.Tick += (_, _) => UpdateMediaProgress();
        _notificationTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(4) };
        _notificationTimer.Tick += (_, _) =>
        {
            _notificationTimer.Stop();
            var nextStatus = _media.Current.IsPlaying ? $"♫ {Shorten(_media.Current.Title, 30)}" : "Sẵn sàng · gọn nhẹ";
            _motion.HideStatusNotification(_state.ReducedMotion, () =>
            {
                _notificationActive = false;
                CompactStatus.Text = nextStatus;
            });
        };
        _focusTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
        _focusTimer.Tick += FocusTimer_Tick;
        _reminderTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(30) };
        _reminderTimer.Tick += ReminderTimer_Tick;
        _fullscreenTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
        _fullscreenTimer.Tick += FullscreenTimer_Tick;
        _lyricsTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(500) };
        _lyricsTimer.Tick += LyricsTimer_Tick;
        _systemTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(12) };
        _systemTimer.Tick += (_, _) => UpdateSystemInfo();
        _volumeApplyTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(140) };
        _volumeApplyTimer.Tick += (_, _) =>
        {
            _volumeApplyTimer.Stop();
            ApplyVolumeSliderValue();
        };
        Closing += Window_Closing;
        _media.Changed += Media_Changed;
        SystemEvents.SessionEnding += SystemEvents_SessionEnding;
        SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
        SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        // Prevent tray/settings interactions from racing the asynchronous settings load.
        _loadingState = true;

        // Create the tray entry first so a later optional-service failure never leaves an
        // otherwise healthy process without a discoverable way to restore or quit it.
        InitializeTray();

        try
        {
            _state = await Task.Run(_store.Load);
        }
        catch (Exception ex)
        {
            _state = new IslandState();
            CrashLogger.Write("Storage", ex, "Settings load failed; Nexa is continuing with default settings.");
            Notify("Không đọc được thiết lập", "Nexa vẫn mở với thiết lập mặc định. Hãy kiểm tra thư mục log nếu lỗi lặp lại.");
        }

        try
        {
            _state.FocusSession ??= new FocusSessionState();
            StartupCheck.IsChecked = _state.StartWithWindows;
            SyncStartupControls(_state.StartWithWindows);
            VersionLabel.Text = $"NEXA  ·  {AppVersion.Display}";
            FullscreenCheck.IsChecked = _state.HideInFullscreen;
            WaterReminderCheck.IsChecked = _state.WaterRemindersEnabled;
            GlassStyleCombo.SelectedValue = IsValidGlassStyle(_state.GlassStyle) ? _state.GlassStyle : "Acrylic";
            _state.GlassStyle = GlassStyleCombo.SelectedValue?.ToString() ?? "Acrylic";
            UiSizeCombo.SelectedValue = _state.UiSize;
            ThemeCombo.SelectedValue = _state.ThemeName;
            AccentHexBox.Text = _state.AccentHex;
            SurfaceOpacitySlider.Value = _state.SurfaceOpacityPercent;
            OpacityValueLabel.Text = $"{_state.SurfaceOpacityPercent}%";
            ReducedMotionCheck.IsChecked = _state.ReducedMotion;
            PinOpenCheck.IsChecked = _state.PinOpen;
            ThemeService.Apply(System.Windows.Application.Current, _state.ThemeName, _state.AccentHex, _state.SurfaceOpacityPercent);
            PopulateMonitorSelector();
            FocusMinutesInput.Text = _state.FocusMinutes.ToString();
            BreakMinutesInput.Text = _state.BreakMinutes.ToString();
            WaterGoalInput.Text = _state.WaterGoalMl.ToString();
            WaterBottleInput.Text = _state.WaterBottleMl.ToString();
            WaterReminderStartInput.Text = _state.WaterReminderStart.ToString("HH:mm");
            WaterReminderEndInput.Text = _state.WaterReminderEnd.ToString("HH:mm");
            WaterReminderIntervalCombo.SelectedValue = _state.WaterReminderIntervalMinutes.ToString();
            _currentPage = IsValidPage(_state.LastPage) ? _state.LastPage : "Music";
            SetWindowPosition();

            var windowHandle = new WindowInteropHelper(this).Handle;
            ApplyGlassStyle();
            _windowSource = HwndSource.FromHwnd(windowHandle);
            _windowSource?.AddHook(WindowMessageHook);
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Startup", ex, "A settings or window integration failed; entering the compact fallback.");
            Notify("Nexa đang chạy ở chế độ an toàn", "Một số thiết lập hoặc tích hợp Windows chưa khởi tạo được. Các chức năng chính vẫn có thể sử dụng.");
            _currentPage = "Music";
            try { SetExpanded(false); SetWindowPosition(); }
            catch (Exception placementError) { CrashLogger.Write("WindowPosition", placementError); }
        }
        finally
        {
            _loadingState = false;
        }

        try
        {
            UpdateWaterView();
            UpdateTaskItems();
            UpdateShelfItems();
            UpdateSystemInfo();
            UpdateReminderTimer();
            RestoreFocusSession();
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Startup", ex, "A non-essential page service failed during initialization.");
            Notify("Một số tính năng chưa sẵn sàng", "Nexa vẫn hoạt động; hãy mở lại trang tương ứng sau khi kiểm tra thiết bị.");
        }

        if (_state.PinOpen) SetExpanded(true);
        if (_state.HideInFullscreen && !StartHidden) _fullscreenTimer.Start();
        if (StartHidden)
        {
            _hiddenByUser = true;
            ResetCompactStatus();
            _motion.StopTransientAnimations(_expanded);
            SetWindowPosition();
            Hide();
            Opacity = 1;
            _fullscreenTimer.Stop();
        }

        try
        {
            await _media.StartAsync();
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Media", ex, "Windows Media Session is unavailable; media controls remain disabled.");
            Notify("Điều khiển nhạc chưa khả dụng", "Windows Media Session không khởi tạo được. Các trang khác vẫn hoạt động bình thường.");
        }

        try { UpdateMedia(_media.Current); }
        catch (Exception ex) { CrashLogger.Write("Media", ex, "Could not render the current media snapshot."); }
        UpdatePageTimers();
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WmDpiChanged = 0x02E0;
        if (message == WmDpiChanged)
            Dispatcher.BeginInvoke(new Action(SetWindowPosition), DispatcherPriority.Loaded);
        return IntPtr.Zero;
    }

    private void SystemEvents_PowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (Dispatcher.HasShutdownStarted)
            return;

        var mode = e.Mode;
        Dispatcher.BeginInvoke(new Action(() => HandlePowerModeChanged(mode)), DispatcherPriority.Loaded);
    }

    private async void HandlePowerModeChanged(PowerModes mode)
    {
        try
        {
            if (_cleanedUp)
                return;

            if (mode == PowerModes.Suspend)
            {
                _motion.StopTransientAnimations(_expanded);
                return;
            }

            if (mode != PowerModes.Resume)
                return;

            _motion.StopTransientAnimations(_expanded);
            SetWindowPosition();
            UpdateReminderTimer();
            UpdatePageTimers();
            await _media.RefreshAfterResumeAsync();

            if (_expanded && IsVisible && _currentPage == "System")
                UpdateSystemInfo();

            if (_state.FocusSession.EndsAtUtc.HasValue)
                FocusTimer_Tick(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            CrashLogger.Write("PowerMode", ex, "Could not refresh Nexa after suspend/resume.");
        }
    }

    private void SystemEvents_DisplaySettingsChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.HasShutdownStarted) return;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            PopulateMonitorSelector();
            SetWindowPosition();
        }), DispatcherPriority.Loaded);
    }

    private void PopulateMonitorSelector()
    {
        if (MonitorCombo is null) return;

        var screens = WinForms.Screen.AllScreens;
        MonitorCombo.Items.Clear();
        ComboBoxItem? selected = null;
        foreach (var screen in screens)
        {
            var item = new ComboBoxItem
            {
                Content = $"{screen.DeviceName} · {screen.Bounds.Width} × {screen.Bounds.Height}",
                Tag = screen.DeviceName
            };
            MonitorCombo.Items.Add(item);
            if (string.Equals(screen.DeviceName, _state.PreferredMonitorDeviceName, StringComparison.OrdinalIgnoreCase))
                selected = item;
        }

        selected ??= MonitorCombo.Items.OfType<ComboBoxItem>().FirstOrDefault(item =>
            string.Equals(item.Tag as string, WinForms.Screen.PrimaryScreen?.DeviceName, StringComparison.OrdinalIgnoreCase))
            ?? MonitorCombo.Items.OfType<ComboBoxItem>().FirstOrDefault();

        MonitorCombo.SelectedItem = selected;
        if (selected?.Tag is string deviceName)
            _state.PreferredMonitorDeviceName = deviceName;
    }

    private void Monitor_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _loadingState ||
            MonitorCombo.SelectedItem is not ComboBoxItem item ||
            item.Tag is not string deviceName)
            return;

        _state.PreferredMonitorDeviceName = deviceName;
        SetWindowPosition();
        SaveState();
    }

    private IslandWindowTarget CalculateWindowTarget(bool expanded)
    {
        try
        {
            var screen = WinForms.Screen.AllScreens.FirstOrDefault(candidate =>
                string.Equals(candidate.DeviceName, _state.PreferredMonitorDeviceName, StringComparison.OrdinalIgnoreCase))
                ?? WinForms.Screen.PrimaryScreen;
            if (screen is null)
                throw new InvalidOperationException("No usable monitor was returned by Windows.");

            var bounds = screen.WorkingArea;
            var dpi = WinInterop.GetDpiScaleForBounds(bounds);
            var workWidth = Math.Max(1, bounds.Width / dpi.X);
            var workHeight = Math.Max(1, bounds.Height / dpi.Y);
            var uiSize = Enum.TryParse<IslandUiSize>(_state.UiSize, true, out var parsed) &&
                         Enum.IsDefined(parsed)
                ? parsed
                : IslandUiSize.Medium;

            _windowSizes = IslandSizingPolicy.Calculate(workWidth, workHeight, uiSize);
            var scale = _windowSizes.UiScale;
            Shell.LayoutTransform = scale == 1
                ? Transform.Identity
                : new ScaleTransform(scale, scale);

            var size = expanded ? _windowSizes.Expanded : _windowSizes.Compact;
            var width = size.Width * scale;
            var height = size.Height * scale;

            // WinForms screen rectangles are physical pixels. Convert the selected work
            // area to DIPs and clamp both axes, including monitors left/above the primary.
            var workLeft = bounds.Left / dpi.X;
            var workTop = bounds.Top / dpi.Y;
            var left = Math.Clamp(
                workLeft + Math.Max(0, (workWidth - width) / 2),
                workLeft,
                workLeft + Math.Max(0, workWidth - width));
            var top = Math.Clamp(
                workTop,
                workTop,
                workTop + Math.Max(0, workHeight - height));

            return new IslandWindowTarget(width, height, left, top);
        }
        catch (Exception ex)
        {
            CrashLogger.Write("WindowPosition", ex, "Falling back to primary-monitor WPF metrics.");
            var width = Math.Max(1, SystemParameters.PrimaryScreenWidth);
            var height = Math.Max(1, SystemParameters.PrimaryScreenHeight);
            var uiSize = Enum.TryParse<IslandUiSize>(_state.UiSize, true, out var parsed) &&
                         Enum.IsDefined(parsed)
                ? parsed
                : IslandUiSize.Medium;
            _windowSizes = IslandSizingPolicy.Calculate(width, height, uiSize);
            var scale = _windowSizes.UiScale;
            Shell.LayoutTransform = scale == 1
                ? Transform.Identity
                : new ScaleTransform(scale, scale);
            var size = expanded ? _windowSizes.Expanded : _windowSizes.Compact;
            var scaledWidth = size.Width * scale;
            var scaledHeight = size.Height * scale;
            return new IslandWindowTarget(
                scaledWidth,
                scaledHeight,
                Math.Max(0, (width - scaledWidth) / 2),
                0);
        }
    }

    private void SetWindowPosition()
    {
        _motion.CancelWindowMorph(keepCurrent: true);
        var target = CalculateWindowTarget(_expanded);
        Width = target.Width;
        Height = target.Height;
        Left = target.Left;
        Top = target.Top;
        Shell.CornerRadius = _expanded ? new CornerRadius(24) : new CornerRadius(33);
    }

    private void SetExpanded(bool expanded)
    {
        if (!expanded && _state.PinOpen) return;
        _collapseTimer.Stop();
        if (_expanded == expanded)
        {
            UpdatePageTimers();
            return;
        }

        _expanded = expanded;
        var target = CalculateWindowTarget(expanded);
        if (expanded)
        {
            SelectPage(_currentPage, animateTransition: false);
            _motion.MorphWindow(target, expanded: true, _state.ReducedMotion, UpdatePageTimers);
        }
        else
        {
            // Stop every content-level animation; the compact/expanded morph itself
            // remains active until the window reaches its target size.
            _motion.StopContentAnimations();
            _motion.MorphWindow(target, expanded: false, _state.ReducedMotion, UpdatePageTimers);
        }

        UpdatePageTimers();
    }

    private void Window_MouseEnter(object sender, WpfMouseEventArgs e)
    {
        _collapseTimer.Stop();
        if (!_expanded)
        {
            _expandTimer.Stop();
            _expandTimer.Start();
        }
    }

    private void Window_MouseLeave(object sender, WpfMouseEventArgs e)
    {
        _expandTimer.Stop();
        if (_state.PinOpen || _draggingFileOver) return;
        _collapseTimer.Stop();
        _collapseTimer.Start();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && e.ClickCount == 1)
        {
            try { DragMove(); }
            catch (InvalidOperationException ex) { CrashLogger.Write("Window", ex, "Window drag could not start."); }
        }
    }

    private void ExpandToggle_Click(object sender, RoutedEventArgs e) => SetExpanded(!_expanded);
    private void Hide_Click(object sender, RoutedEventArgs e)
    {
        if (_tray is null)
        {
            Notify("Không thể ẩn Nexa Island", "Khay hệ thống không khả dụng; hãy đóng cửa sổ để thoát ứng dụng.");
            return;
        }
        _hiddenByUser = true;
        _fullscreenTimer.Stop();
        ResetCompactStatus();
        _motion.StopTransientAnimations(_expanded);
        Hide();
        UpdatePageTimers();
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string page) SelectPage(page);
    }

    private void SelectPage(string page, bool animateTransition = true)
    {
        if (!IsValidPage(page)) page = "Music";
        var pageChanged = !string.Equals(_currentPage, page, StringComparison.Ordinal);
        _currentPage = page;
        _state.LastPage = page;
        if (IsLoaded) SaveState();

        PageMusic.Visibility = page == "Music" ? Visibility.Visible : Visibility.Collapsed;
        PageLyrics.Visibility = page == "Lyrics" ? Visibility.Visible : Visibility.Collapsed;
        PageFocus.Visibility = page == "Focus" ? Visibility.Visible : Visibility.Collapsed;
        PageWater.Visibility = page == "Water" ? Visibility.Visible : Visibility.Collapsed;
        PageTasks.Visibility = page == "Tasks" ? Visibility.Visible : Visibility.Collapsed;
        PageShelf.Visibility = page == "Shelf" ? Visibility.Visible : Visibility.Collapsed;
        PageSystem.Visibility = page == "System" ? Visibility.Visible : Visibility.Collapsed;
        PageSettings.Visibility = page == "Settings" ? Visibility.Visible : Visibility.Collapsed;

        var selectedPage = page switch
        {
            "Music" => PageMusic,
            "Lyrics" => PageLyrics,
            "Focus" => PageFocus,
            "Water" => PageWater,
            "Tasks" => PageTasks,
            "Shelf" => PageShelf,
            "System" => PageSystem,
            _ => PageSettings
        };

        if (animateTransition && pageChanged && _expanded && IsVisible)
            _motion.AnimatePageTransition(selectedPage, _state.ReducedMotion);
        else
            _motion.CancelPageTransitions();

        UpdateNavigationState();
        if (page == "System") UpdateSystemInfo();
        if (page == "Music") UpdateMedia(_media.Current);
        UpdatePageTimers();
    }

    private void UpdateNavigationState()
    {
        if (NavItems is null) return;

        Button? selectedButton = null;
        foreach (var button in NavItems.Children.OfType<Button>())
        {
            var isSelected = string.Equals(button.Tag as string, _currentPage, StringComparison.Ordinal);
            if (isSelected) selectedButton = button;
            button.Background = isSelected
                ? (System.Windows.Media.Brush)FindResource("NavigationSelectedGradientBrush")
                : System.Windows.Media.Brushes.Transparent;
            button.BorderBrush = isSelected
                ? (System.Windows.Media.Brush)FindResource("NavigationSelectedBorderBrush")
                : System.Windows.Media.Brushes.Transparent;
            button.Foreground = isSelected
                ? (System.Windows.Media.Brush)FindResource("AccentBrush")
                : (System.Windows.Media.Brush)FindResource("MutedTextBrush");
        }

        _motion.MoveNavigationIndicator(selectedButton, _state.ReducedMotion);
    }

    private void UpdatePageTimers()
    {
        var pageIsVisible = _expanded && IsVisible;
        if (pageIsVisible && _currentPage == "Lyrics" && _lyricLines.Count > 0) _lyricsTimer.Start();
        else _lyricsTimer.Stop();

        if (pageIsVisible && _currentPage == "System") _systemTimer.Start();
        else _systemTimer.Stop();

        var musicIsPlayingAndVisible = pageIsVisible && _currentPage == "Music" &&
                                       _media.Current.IsPlaying && ExpandedArea.Opacity >= 0.99;
        if (musicIsPlayingAndVisible)
            _mediaProgressTimer.Start();
        else
        {
            _mediaProgressTimer.Stop();
            _motion.CancelContentAnimation(SeekSlider);
        }

        if (!pageIsVisible || _currentPage != "Water")
            _motion.CancelContentAnimation(WaterProgress);

        _motion.SetMusicPulse(musicIsPlayingAndVisible, _state.ReducedMotion);
        UpdateFocusTimerCadence();
    }

    private void UpdateFocusTimerCadence()
    {
        _focusTimer.Stop();
        if (!_state.FocusSession.EndsAtUtc.HasValue) return;

        var remaining = FocusSessionClock.GetRemaining(
            _state.FocusSession, DateTimeOffset.UtcNow,
            TimeSpan.FromMinutes(ParseMinutes(FocusMinutesInput.Text, 25)));
        _focusTimer.Interval = _expanded && IsVisible && _currentPage == "Focus"
            ? TimeSpan.FromSeconds(1)
            : (remaining > TimeSpan.FromSeconds(1) ? remaining : TimeSpan.FromSeconds(1));
        _focusTimer.Start();
    }

    private void InitializeTray()
    {
        try
        {
            var resource = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/nexa.ico"));
            if (resource is null)
                throw new FileNotFoundException("The embedded tray icon resource Assets/nexa.ico is missing.");

            using var stream = resource.Stream;
            _tray = new WinForms.NotifyIcon
            {
                Icon = new DrawingIcon(stream),
                Text = "Nexa Island",
                Visible = true
            };
            _tray.DoubleClick += (_, _) => ShowFromTray();

            var menu = new WinForms.ContextMenuStrip();
            menu.Items.Add("Ẩn / hiện Nexa Island", null, (_, _) =>
            {
                if (IsVisible) Hide_Click(this, new RoutedEventArgs());
                else ShowFromActivation();
            });
            menu.Items.Add("Cài đặt", null, (_, _) => ShowSettingsFromTray());
            menu.Items.Add("Mở thư mục log", null, (_, _) => OpenLogFolderFromTray());
            menu.Items.Add(new WinForms.ToolStripSeparator());
            var startup = new WinForms.ToolStripMenuItem("Khởi động cùng Windows")
            {
                Tag = "startup-setting",
                Checked = _state.StartWithWindows,
                CheckOnClick = true
            };
            startup.CheckedChanged += (_, _) =>
            {
                if (!_loadingState && !_updatingStartupCheck)
                    SetStartup(startup.Checked);
            };
            menu.Items.Add(startup);
            menu.Items.Add("Thoát", null, (_, _) => QuitApplication());
            _tray.ContextMenuStrip = menu;
        }
        catch (Exception ex)
        {
            _tray?.Dispose();
            _tray = null;
            CrashLogger.Write("Tray", ex, "System tray initialization failed; the visible window remains the recovery surface.");
            Notify("Khay hệ thống chưa khả dụng", "Nexa vẫn hiển thị trên màn hình. Dùng nút đóng cửa sổ để thoát ứng dụng.");
        }
    }

    private void ShowFromTray() => ShowFromActivation();

    private void ShowSettingsFromTray()
    {
        ShowFromActivation();
        SetExpanded(true);
        SelectPage("Settings");
    }

    private void OpenLogFolderFromTray()
    {
        try
        {
            var path = Path.GetDirectoryName(CrashLogger.CurrentLogPath)
                ?? Path.Combine(Path.GetTempPath(), "NexaIsland", "logs");
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Tray", ex, "Could not open the log folder.");
            ShowModalDialog(() => MessageBox.Show(
                this,
                $"Không mở được thư mục log. Nhật ký gần nhất: {CrashLogger.CurrentLogPath}",
                "Nexa Island", MessageBoxButton.OK, MessageBoxImage.Warning));
        }
    }

    public void ShowFromActivation()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(new Action(ShowFromActivation));
            return;
        }

        _hiddenByUser = false;
        _hiddenByFullscreen = false;
        _motion.StopTransientAnimations(_expanded);
        Opacity = 1;
        Show();
        Visibility = Visibility.Visible;
        WindowState = WindowState.Normal;
        Topmost = true;
        if (_state.PinOpen)
        {
            if (_expanded) SetWindowPosition();
            else SetExpanded(true);
        }
        else if (_expanded)
        {
            SetExpanded(false);
        }
        else
        {
            // A hide/activation can interrupt a morph while _expanded already reflects
            // its target state. Recalculate geometry so the next show never stays halfway.
            SetWindowPosition();
        }
        Activate();
        if (_state.HideInFullscreen) _fullscreenTimer.Start();
        UpdatePageTimers();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (!_reallyExit && _tray is not null)
        {
            e.Cancel = true;
            _fullscreenTimer.Stop();
            ResetCompactStatus();
            _motion.StopTransientAnimations(_expanded);
            Hide();
            return;
        }
        // If tray creation failed, closing the window must still let the user exit.
        _reallyExit = true;
        if (_cleanedUp) return;
        _cleanedUp = true;
        _motion.StopAll(_expanded);
        SaveState();
        SystemEvents.SessionEnding -= SystemEvents_SessionEnding;
        SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
        SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
        _windowSource?.RemoveHook(WindowMessageHook);
        _windowSource = null;
        _expandTimer.Stop(); _collapseTimer.Stop(); _focusTimer.Stop(); _reminderTimer.Stop();
        _fullscreenTimer.Stop(); _lyricsTimer.Stop(); _systemTimer.Stop(); _mediaProgressTimer.Stop(); _notificationTimer.Stop(); _volumeApplyTimer.Stop();
        _lyricsCancellation?.Cancel();
        _lyricsCancellation?.Dispose();
        _media.Changed -= Media_Changed;
        _media.Dispose();
        if (_tray is not null) { _tray.Visible = false; _tray.Dispose(); _tray = null; }
    }

    public void PrepareForShutdown() => _reallyExit = true;

    private void QuitApplication()
    {
        _reallyExit = true;
        Close();
    }

    private void SystemEvents_SessionEnding(object? sender, SessionEndingEventArgs e)
    {
        _reallyExit = true;
        Dispatcher.BeginInvoke(new Action(SaveState));
    }

    private void SaveState()
    {
        try { _store.Save(_state); }
        catch (Exception ex)
        {
            CrashLogger.Write("Storage", ex, "Could not save application state.");
            if (IsLoaded && IsVisible) Notify("Không lưu được thiết lập", ex.Message);
        }
    }

    private void UpdateReminderTimer()
    {
        var now = DateTime.Now;
        var candidates = new List<DateTime>();
        if (TaskCollectionService.GetNextReminderAt(_state.Tasks) is DateTime nextTaskReminder)
            candidates.Add(nextTaskReminder);

        var todayWater = WaterIntakeService.GetDailyTotal(_state.WaterEntries, now);
        if (_state.WaterRemindersEnabled)
        {
            candidates.Add(DateTime.Today.AddDays(1)); // Re-evaluate the goal after the local day changes.
            if (WaterReminderPolicy.GetNextReminderAt(
                now,
                _state.LastWaterReminder,
                _state.WaterReminderStart.TimeOfDay,
                _state.WaterReminderEnd.TimeOfDay,
                _state.WaterReminderIntervalMinutes,
                todayWater,
                _state.WaterGoalMl) is DateTime nextWater)
            {
                candidates.Add(nextWater);
            }
        }

        if (candidates.Count == 0)
        {
            _reminderTimer.Stop();
            return;
        }

        var next = candidates.Min();
        var delay = next - now;
        if (delay < TimeSpan.FromSeconds(1)) delay = TimeSpan.FromSeconds(1);
        if (delay > TimeSpan.FromHours(24)) delay = TimeSpan.FromHours(24);
        _reminderTimer.Interval = delay;
        _reminderTimer.Stop();
        _reminderTimer.Start();
    }

    private void ReminderTimer_Tick(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        var changed = false;
        var dueTasks = TaskCollectionService.MarkDueRemindersShown(_state.Tasks, now).ToArray();
        if (dueTasks.Length > 0)
        {
            var names = string.Join(", ", dueTasks.Take(3).Select(item => item.Title));
            var suffix = dueTasks.Length > 3 ? $" và {dueTasks.Length - 3} việc khác" : string.Empty;
            Notify($"Có {dueTasks.Length} công việc đến hạn", names + suffix);
            changed = true;
        }
        var todayWater = WaterIntakeService.GetDailyTotal(_state.WaterEntries, now);
        if (_state.WaterRemindersEnabled && WaterReminderPolicy.IsReminderDue(
            now,
            _state.LastWaterReminder,
            _state.WaterReminderStart.TimeOfDay,
            _state.WaterReminderEnd.TimeOfDay,
            _state.WaterReminderIntervalMinutes,
            todayWater,
            _state.WaterGoalMl))
        {
            _state.LastWaterReminder = now;
            Notify("Đến giờ uống nước", "Dành một chút thời gian uống nước nhé.");
            changed = true;
        }
        if (changed) SaveState();
        UpdateReminderTimer();
    }


    private void ResetCompactStatus()
    {
        _notificationTimer.Stop();
        _notificationActive = false;
        CompactStatus.Text = _media.Current.IsPlaying
            ? $"♫ {Shorten(_media.Current.Title, 30)}"
            : "Sẵn sàng · gọn nhẹ";
        _motion.StopStatusNotification();
    }

    private void Notify(string title, string message)
    {
        try
        {
            if (_tray is not null)
            {
                _tray.BalloonTipTitle = title;
                _tray.BalloonTipText = message.Length > 180 ? message[..180] : message;
                _tray.BalloonTipIcon = WinForms.ToolTipIcon.Info;
                _tray.ShowBalloonTip(3000);
            }
        }
        catch (Exception ex) { CrashLogger.Write("Notification", ex, "Tray balloon notification failed; showing status in the island."); }

        _notificationActive = true;
        CompactStatus.Text = title;
        _motion.ShowStatusNotification(_state.ReducedMotion);
        _notificationTimer.Stop();
        _notificationTimer.Start();
    }

    // Media controls are event-driven. No recurring media polling runs while idle.
    private void Media_Changed(object? sender, MediaSnapshot snapshot)
    {
        Dispatcher.BeginInvoke(new Action(() => UpdateMedia(snapshot)));
    }

    private void UpdateMedia(MediaSnapshot snapshot)
    {
        TrackTitle.Text = snapshot.Title;
        TrackArtist.Text = snapshot.Artist;
        PlaybackSource.Text = string.IsNullOrWhiteSpace(snapshot.Source) ? "Phiên đa phương tiện Windows" : snapshot.Source;
        PlayPauseButton.Content = snapshot.IsPlaying ? "Ⅱ Tạm dừng" : "▶ Phát";
        var duration = snapshot.Duration.TotalSeconds;
        SeekSlider.Maximum = duration > 0 ? duration : 100;
        if (!SeekSlider.IsMouseCaptureWithin)
            SeekSlider.Value = duration > 0 ? Math.Clamp(snapshot.Position.TotalSeconds, 0, duration) : 0;
        MediaPosition.Text = FormatTime(snapshot.Position);
        MediaDuration.Text = duration > 0 ? FormatTime(snapshot.Duration) : "0:00";
        if (!_notificationActive)
            CompactStatus.Text = snapshot.IsPlaying ? $"♫ {Shorten(snapshot.Title, 30)}" : "Sẵn sàng · gọn nhẹ";
        UpdatePageTimers();
        var key = snapshot.Title + "|" + snapshot.Artist;
        if (_lyricsLoading && _requestedLyricsTrack.Length > 0 && _requestedLyricsTrack != key)
            _lyricsCancellation?.Cancel();
        if (_loadedLyricsTrack.Length > 0 && _loadedLyricsTrack != key)
        {
            _lyricsCancellation?.Cancel();
            _lyricLines = Array.Empty<LyricLine>();
            LyricsList.Items.Clear();
            LyricsStatus.Text = "Bài hát đã thay đổi. Hãy tìm lời cho bài hiện tại.";
            _loadedLyricsTrack = "";
            _lyricsTimer.Stop();
        }
    }

    private void UpdateMediaProgress()
    {
        if (!_expanded || !IsVisible || _currentPage != "Music" || !_media.Current.IsPlaying)
        {
            _mediaProgressTimer.Stop();
            return;
        }

        var position = _media.CurrentPosition;
        var duration = _media.Current.Duration;
        if (duration > TimeSpan.Zero)
        {
            SeekSlider.Maximum = duration.TotalSeconds;
            if (!SeekSlider.IsMouseCaptureWithin)
                _motion.AnimateSlider(SeekSlider, Math.Clamp(position.TotalSeconds, 0, duration.TotalSeconds), _state.ReducedMotion);
        }
        MediaPosition.Text = FormatTime(position);
    }

    private static string FormatTime(TimeSpan time) => $"{(int)time.TotalMinutes}:{Math.Max(0, time.Seconds):00}";
    private static string Shorten(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
    private async void PlayPause_Click(object sender, RoutedEventArgs e) => await _media.TogglePlayPauseAsync();
    private async void Previous_Click(object sender, RoutedEventArgs e) => await _media.PreviousAsync();
    private async void Next_Click(object sender, RoutedEventArgs e) => await _media.NextAsync();

    private async void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (!_expanded || !IsVisible || _currentPage != "Music")
            return;

        if (Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase or
            System.Windows.Controls.PasswordBox or System.Windows.Controls.ComboBox or System.Windows.Controls.DatePicker)
            return;

        if (Keyboard.Modifiers == ModifierKeys.Control && (e.Key == Key.Left || e.Key == Key.Right))
        {
            var duration = _media.Current.Duration;
            if (duration <= TimeSpan.Zero) return;

            var offset = e.Key == Key.Left ? TimeSpan.FromSeconds(-5) : TimeSpan.FromSeconds(5);
            var target = _media.CurrentPosition + offset;
            target = target < TimeSpan.Zero ? TimeSpan.Zero : target > duration ? duration : target;
            e.Handled = true;
            await _media.SeekAsync(target);
            return;
        }

        if (Keyboard.Modifiers != ModifierKeys.None)
            return;

        switch (e.Key)
        {
            case Key.Space when Keyboard.FocusedElement is not System.Windows.Controls.Primitives.ButtonBase:
            case Key.MediaPlayPause:
                e.Handled = true;
                await _media.TogglePlayPauseAsync();
                break;
            case Key.MediaNextTrack:
                e.Handled = true;
                await _media.NextAsync();
                break;
            case Key.MediaPreviousTrack:
                e.Handled = true;
                await _media.PreviousAsync();
                break;
        }
    }

    private async void SeekSlider_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (SeekSlider.Maximum > 0) await _media.SeekAsync(TimeSpan.FromSeconds(SeekSlider.Value));
    }

    private async void LoadLyrics_Click(object sender, RoutedEventArgs e)
    {
        if (_lyricsLoading) return;
        var snapshot = _media.Current;
        if (snapshot.Title == "Chưa có nội dung đang phát" || string.IsNullOrWhiteSpace(snapshot.Title))
        {
            LyricsStatus.Text = "Chưa phát bài hát nào.";
            return;
        }
        _lyricsLoading = true;
        _requestedLyricsTrack = snapshot.Title + "|" + snapshot.Artist;
        LyricsStatus.Text = "Đang tìm lời bài hát trên LRCLIB…";
        try
        {
            _lyricsCancellation?.Cancel();
            _lyricsCancellation?.Dispose();
            _lyricsCancellation = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            var document = await _lyricsService.GetLyricsAsync(snapshot.Title, snapshot.Artist,
                _lyricsCancellation.Token, snapshot.Duration, snapshot.Album);
            var latest = _media.Current;
            if (!string.Equals(snapshot.Title + "|" + snapshot.Artist, latest.Title + "|" + latest.Artist, StringComparison.Ordinal))
            {
                LyricsStatus.Text = "Bài hát đã thay đổi trong lúc tải. Hãy tải lời cho bài hiện tại.";
                return;
            }
            _lyricLines = document.SyncedLines;
            _loadedLyricsTrack = snapshot.Title + "|" + snapshot.Artist;
            LyricsList.Items.Clear();
            _previousLyricIndex = -1;

            IEnumerable<string> displayLines = document.Kind == LyricsKind.Synced
                ? document.SyncedLines.Select(line => line.Text)
                : document.PlainLines;
            foreach (var line in displayLines)
            {
                var item = new TextBlock
                {
                    Text = line,
                    Foreground = LyricNormalBrush,
                    FontSize = 13,
                    Margin = new Thickness(5, 5, 5, 5),
                    MinHeight = string.IsNullOrWhiteSpace(line) ? 8 : 0,
                    TextWrapping = TextWrapping.Wrap
                };
                LyricsList.Items.Add(item);
            }

            LyricsStatus.Text = document.Kind switch
            {
                LyricsKind.Synced => $"Đã tải {document.SyncedLines.Count} dòng lời đồng bộ · LRCLIB",
                LyricsKind.Plain => $"Đã tải {document.PlainLines.Count} dòng lời văn bản · LRCLIB (không đồng bộ thời gian)",
                _ => "Không tìm thấy lời bài hát cho bài này."
            };

            if (document.Kind == LyricsKind.Synced && PageLyrics.Visibility == Visibility.Visible)
            {
                _lyricsTimer.Start();
                UpdateLyricsHighlight();
            }
            else
            {
                _lyricsTimer.Stop();
            }
        }
        catch (OperationCanceledException)
        {
            LyricsStatus.Text = "Đã hủy yêu cầu tải lời bài hát.";
        }
        catch (HttpRequestException ex)
        {
            LyricsStatus.Text = "Không kết nối được LRCLIB. Kiểm tra mạng rồi thử lại.";
            CrashLogger.Write("Lyrics", ex);
        }
        catch (Exception ex)
        {
            LyricsStatus.Text = "Không tải được lời bài hát. Hãy thử lại.";
            CrashLogger.Write("Lyrics", ex);
        }
        finally
        {
            _lyricsLoading = false;
            _requestedLyricsTrack = "";
        }
    }

    private void LyricsTimer_Tick(object? sender, EventArgs e) => UpdateLyricsHighlight();
    private void UpdateLyricsHighlight()
    {
        if (_lyricLines.Count == 0) return;
        var position = _media.CurrentPosition;
        var low = 0;
        var high = _lyricLines.Count - 1;
        var index = -1;
        while (low <= high)
        {
            var middle = low + ((high - low) / 2);
            if (_lyricLines[middle].Time <= position)
            {
                index = middle;
                low = middle + 1;
            }
            else high = middle - 1;
        }
        if (index < 0 || index >= LyricsList.Items.Count || index == _previousLyricIndex) return;
        if (_previousLyricIndex >= 0 && _previousLyricIndex < LyricsList.Items.Count &&
            LyricsList.Items[_previousLyricIndex] is TextBlock previous)
        {
            previous.Foreground = LyricNormalBrush;
            previous.FontWeight = FontWeights.Normal;
        }
        if (LyricsList.Items[index] is TextBlock current)
        {
            current.Foreground = LyricCurrentBrush;
            current.FontWeight = FontWeights.SemiBold;
        }
        _previousLyricIndex = index;
        LyricsList.ScrollIntoView(LyricsList.Items[index]);
    }

    private FocusSessionTransition AdvanceFocusSession(DateTimeOffset nowUtc)
    {
        var completedSession = FocusSessionClock.GetCompletedSession(_state.FocusSession, nowUtc);
        if (completedSession is not null)
            _state.FocusHistory = FocusStatisticsService.AddCompletedSession(_state.FocusHistory, completedSession, nowUtc);

        return FocusSessionClock.Advance(
            _state.FocusSession, nowUtc,
            TimeSpan.FromMinutes(ParseMinutes(BreakMinutesInput.Text, 5)));
    }

    private void RestoreFocusSession()
    {
        var transition = AdvanceFocusSession(DateTimeOffset.UtcNow);
        NotifyFocusTransition(transition);
        UpdateFocusStatus();
        UpdateFocusCountdown();
        UpdateFocusTimerCadence();
        UpdateFocusStatistics();
        if (transition != FocusSessionTransition.None) SaveState();
    }

    private void FocusStart_Click(object sender, RoutedEventArgs e)
    {
        var focusMinutes = ParseMinutes(FocusMinutesInput.Text, 25);
        _state.FocusMinutes = focusMinutes;
        _state.BreakMinutes = ParseMinutes(BreakMinutesInput.Text, 5);
        FocusSessionClock.Start(_state.FocusSession, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(focusMinutes));
        UpdateFocusStatus();
        UpdateFocusCountdown();
        UpdateFocusTimerCadence();
        SaveState();
    }

    private void FocusPause_Click(object sender, RoutedEventArgs e)
    {
        FocusSessionClock.Pause(_state.FocusSession, DateTimeOffset.UtcNow);
        UpdateFocusStatus();
        UpdateFocusCountdown();
        UpdateFocusTimerCadence();
        SaveState();
    }

    private void FocusReset_Click(object sender, RoutedEventArgs e)
    {
        FocusSessionClock.Reset(_state.FocusSession);
        UpdateFocusStatus();
        UpdateFocusCountdown();
        UpdateFocusTimerCadence();
        SaveState();
    }

    private void FocusTimer_Tick(object? sender, EventArgs e)
    {
        var transition = AdvanceFocusSession(DateTimeOffset.UtcNow);
        NotifyFocusTransition(transition);
        UpdateFocusStatus();
        UpdateFocusCountdown();
        UpdateFocusTimerCadence();
        if (transition != FocusSessionTransition.None)
        {
            SaveState();
            UpdateFocusStatistics();
        }
    }

    private void NotifyFocusTransition(FocusSessionTransition transition)
    {
        switch (transition)
        {
            case FocusSessionTransition.FocusCompleted:
                Notify("Hoàn thành phiên tập trung", "Đã bắt đầu thời gian nghỉ ngắn.");
                break;
            case FocusSessionTransition.BreakCompleted:
                Notify("Kết thúc thời gian nghỉ", "Sẵn sàng bắt đầu phiên tập trung tiếp theo.");
                break;
            case FocusSessionTransition.FocusAndBreakCompleted:
                Notify("Đã hoàn thành chu kỳ", "Cả phiên tập trung và giờ nghỉ đã trôi qua khi Nexa không chạy.");
                break;
        }
    }

    private void UpdateFocusStatus()
    {
        var session = _state.FocusSession;
        FocusStatus.Text = session.EndsAtUtc.HasValue
            ? (session.IsBreak ? "Đang nghỉ" : "Đang tập trung")
            : session.PausedRemainingTicks > 0
                ? (session.IsBreak ? "Đã tạm dừng giờ nghỉ" : "Đã tạm dừng")
                : session.CompletedFocusSessions > 0 ? "Đã hoàn thành chu kỳ" : "Phiên làm việc";
        FocusStartButton.Content = session.PausedRemainingTicks > 0 ? "Tiếp tục" : "Bắt đầu";
        FocusStartButton.IsEnabled = !session.EndsAtUtc.HasValue;
        FocusCompletedCount.Text = $"Đã hoàn thành: {session.CompletedFocusSessions} phiên";
    }

    private void UpdateFocusCountdown()
    {
        var remaining = FocusSessionClock.GetRemaining(
            _state.FocusSession, DateTimeOffset.UtcNow,
            TimeSpan.FromMinutes(ParseMinutes(FocusMinutesInput.Text, 25)));
        FocusCountdown.Text = $"{(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}";
    }

    private void UpdateFocusStatistics()
    {
        var days = FocusStatisticsService.GetLastSevenDays(
            _state.FocusHistory, DateTimeOffset.UtcNow, TimeZoneInfo.Local);
        var today = days[^1];
        var weekSessions = days.Sum(day => day.CompletedSessions);
        var weekTicks = days.Sum(day => day.FocusDuration.Ticks);
        var maxMinutes = Math.Max(1d, days.Max(day => day.FocusDuration.TotalMinutes));

        FocusTodaySummary.Text = $"Hôm nay: {today.CompletedSessions} phiên · {FormatFocusDuration(today.FocusDuration)}";
        FocusWeekSummary.Text = $"7 ngày: {weekSessions} phiên · {FormatFocusDuration(TimeSpan.FromTicks(weekTicks))}";
        FocusHistoryList.ItemsSource = days.Select(day => new
        {
            Day = day.Date.ToDateTime(TimeOnly.MinValue).ToString("ddd dd/MM"),
            Minutes = day.FocusDuration.TotalMinutes,
            MaxMinutes = maxMinutes,
            Details = $"{day.CompletedSessions} phiên · {FormatFocusDuration(day.FocusDuration)}"
        }).ToArray();
    }

    private static string FormatFocusDuration(TimeSpan duration)
    {
        var minutes = Math.Max(0, (int)duration.TotalMinutes);
        return minutes >= 60 ? $"{minutes / 60} giờ {minutes % 60} phút" : $"{minutes} phút";
    }

    private static int ParseMinutes(string value, int fallback)
        => int.TryParse(value, out var n) ? Math.Clamp(n, 1, 180) : fallback;

    // Water tracking and local persistence rules live in NexaIsland.Core.
    private void AddWater_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && int.TryParse(button.Tag?.ToString(), out var amount))
            AddWaterAmount(amount);
    }

    private void AddWaterBottle_Click(object sender, RoutedEventArgs e) =>
        AddWaterAmount(_state.WaterBottleMl);

    private void AddWaterAmount(int amount)
    {
        if (!WaterIntakeService.AddEntry(_state.WaterEntries, amount, DateTime.Now, TimeSpan.FromDays(365)))
            return;

        SaveState();
        UpdateWaterView();
        UpdateReminderTimer();
    }

    private void SaveWaterBottle_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(WaterBottleInput.Text, out var amount) || amount is < 50 or > 2000)
        {
            Notify("Dung tích không hợp lệ", "Nhập dung tích bình từ 50 đến 2.000 ml.");
            return;
        }

        _state.WaterBottleMl = amount;
        WaterBottleInput.Text = amount.ToString();
        SaveState();
        UpdateWaterView();
        Notify("Đã lưu dung tích bình", $"Nút ghi nhanh sẽ thêm {amount:N0} ml mỗi lần.");
    }

    private void SaveWaterReminderSettings_Click(object sender, RoutedEventArgs e)
    {
        if (!TimeOnly.TryParse(WaterReminderStartInput.Text, out var start) ||
            !TimeOnly.TryParse(WaterReminderEndInput.Text, out var end))
        {
            Notify("Giờ nhắc không hợp lệ", "Nhập giờ theo định dạng HH:mm, ví dụ 08:00 và 22:00.");
            return;
        }

        if (!int.TryParse(WaterReminderIntervalCombo.SelectedValue?.ToString(), out var interval))
        {
            Notify("Chu kỳ nhắc không hợp lệ", "Chọn một chu kỳ nhắc trong danh sách.");
            return;
        }

        _state.WaterReminderStart = DateTime.Today.Add(start.ToTimeSpan());
        _state.WaterReminderEnd = DateTime.Today.Add(end.ToTimeSpan());
        _state.WaterReminderIntervalMinutes = WaterReminderPolicy.NormalizeIntervalMinutes(interval);
        SaveState();
        UpdateReminderTimer();
        Notify("Đã lưu lịch nhắc", $"Nhắc mỗi {_state.WaterReminderIntervalMinutes} phút trong khung giờ {start:HH:mm}–{end:HH:mm}.");
    }

    private void UndoLastWater_Click(object sender, RoutedEventArgs e)
    {
        if (!WaterIntakeService.UndoLastEntry(_state.WaterEntries)) return;

        SaveState();
        UpdateWaterView();
        UpdateReminderTimer();
    }

    private void SaveWaterGoal_Click(object sender, RoutedEventArgs e)
    {
        _state.WaterGoalMl = int.TryParse(WaterGoalInput.Text, out var goal) ? Math.Clamp(goal, 250, 10000) : 2000;
        WaterGoalInput.Text = _state.WaterGoalMl.ToString();
        SaveState(); UpdateWaterView(); UpdateReminderTimer();
    }

    private void WaterReminder_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loadingState) return;
        _state.WaterRemindersEnabled = WaterReminderCheck.IsChecked == true;
        if (_state.WaterRemindersEnabled && !_state.LastWaterReminder.HasValue) _state.LastWaterReminder = DateTime.Now;
        SaveState(); UpdateReminderTimer();
    }

    private void UpdateWaterView()
    {
        var today = DateTime.Today;
        var total = WaterIntakeService.GetDailyTotal(_state.WaterEntries, today);
        var progress = WaterIntakeService.GetProgressPercent(total, _state.WaterGoalMl);
        WaterAmount.Text = $"{total:N0} ml";
        WaterProgressText.Text = $"Mục tiêu hôm nay: {_state.WaterGoalMl:N0} ml · {progress}%";
        if (_expanded && IsVisible && _currentPage == "Water")
            _motion.AnimateProgress(WaterProgress, progress, _state.ReducedMotion);
        else
        {
            _motion.CancelContentAnimation(WaterProgress);
            WaterProgress.Value = progress;
        }
        UndoWaterButton.IsEnabled = _state.WaterEntries.Count > 0;
        AddMyBottleButton.Content = $"+{_state.WaterBottleMl:N0} ml · bình của tôi";
        if (WaterGoalInput is not null) WaterGoalInput.Text = _state.WaterGoalMl.ToString();

        var history = WaterIntakeService.GetDailyHistory(_state.WaterEntries, today);
        WaterHistoryText.Text = string.Join("   ·   ", history.Select(day =>
            $"{day.Date:dd/MM}: {day.Milliliters:N0} ml"));
    }

    // Tasks support quick date/time tokens, filtering, editing and recurrence.
    private TaskRecurrence SelectedTaskRecurrence =>
        Enum.TryParse<TaskRecurrence>(TaskRecurrenceCombo.SelectedValue?.ToString(), true, out var recurrence) &&
        Enum.IsDefined(recurrence)
            ? recurrence
            : TaskRecurrence.None;

    private void AddTask_Click(object sender, RoutedEventArgs e)
    {
        var parsed = QuickTaskEntryParser.Parse(TaskInput.Text, DateTime.Now);
        if (parsed.Title.Length == 0) return;

        DateTime? due = parsed.DueAt;
        if (TaskDueDate.SelectedDate is DateTime selectedDate)
        {
            var time = parsed.TimeOfDay ??
                (QuickTaskEntryParser.TryParseTime(TaskDueTimeInput.Text, out var enteredTime)
                    ? enteredTime : new TimeOnly(17, 0));
            due = selectedDate.Date.Add(time.ToTimeSpan());
        }

        var recurrence = SelectedTaskRecurrence;
        if (recurrence != TaskRecurrence.None && due is null)
        {
            Notify("Thiếu ngày đến hạn", "Chọn ngày hoặc nhập #today / #tomorrow để thiết lập lịch lặp.");
            return;
        }

        if (!TaskCollectionService.TrySave(
            _state.Tasks, _editingTaskId, parsed.Title, due, recurrence, out _))
        {
            Notify("Không lưu được công việc", "Công việc có thể đã bị xóa hoặc dữ liệu nhập không hợp lệ.");
            return;
        }

        ClearTaskEditor();
        SaveState();
        UpdateTaskItems();
        UpdateReminderTimer();
    }

    private void EditTask_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not Guid id) return;
        var task = _state.Tasks.FirstOrDefault(item => item.Id == id);
        if (task is null) return;

        _editingTaskId = id;
        TaskInput.Text = task.Title;
        TaskDueDate.SelectedDate = task.DueAt?.Date;
        TaskDueTimeInput.Text = task.DueAt?.ToString("HH:mm") ?? "17:00";
        TaskRecurrenceCombo.SelectedValue = task.Recurrence.ToString();
        TaskSaveButton.Content = "Lưu";
        TaskCancelEditButton.Visibility = Visibility.Visible;
        TaskInput.Focus();
        TaskInput.CaretIndex = TaskInput.Text.Length;
    }

    private void CancelTaskEdit_Click(object sender, RoutedEventArgs e) => ClearTaskEditor();

    private void ClearTaskEditor()
    {
        _editingTaskId = null;
        TaskInput.Clear();
        TaskDueDate.SelectedDate = null;
        TaskDueTimeInput.Text = "17:00";
        TaskRecurrenceCombo.SelectedValue = TaskRecurrence.None.ToString();
        TaskSaveButton.Content = "Thêm";
        TaskCancelEditButton.Visibility = Visibility.Collapsed;
    }

    private void TaskFilter_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) UpdateTaskItems();
    }

    private void UpdateTaskItems()
    {
        TaskItems.Children.Clear();
        var filter = TaskFilterCombo.SelectedValue?.ToString() switch
        {
            "Open" => TaskListFilter.Open,
            "Done" => TaskListFilter.Done,
            _ => TaskListFilter.All
        };
        var tasks = TaskCollectionService.Filter(_state.Tasks, filter).ToArray();

        foreach (var task in tasks)
        {
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3), LastChildFill = false };
            var remove = new Button
            {
                Content = "×", Width = 30, Padding = new Thickness(4),
                Tag = task.Id, ToolTip = "Xóa công việc"
            };
            remove.Click += RemoveTask_Click;
            DockPanel.SetDock(remove, Dock.Right);
            row.Children.Add(remove);

            var edit = new Button
            {
                Content = "Sửa", Width = 42, Padding = new Thickness(3),
                Tag = task.Id, ToolTip = "Sửa công việc"
            };
            edit.Click += EditTask_Click;
            DockPanel.SetDock(edit, Dock.Right);
            row.Children.Add(edit);

            var check = new CheckBox
            {
                Content = new TextBlock { Text = task.Title, TextWrapping = TextWrapping.Wrap },
                IsChecked = task.IsDone,
                Foreground = new SolidColorBrush(Color.FromRgb(236, 241, 249)),
                VerticalAlignment = VerticalAlignment.Center,
                Tag = task.Id
            };
            check.Checked += TaskCheck_Changed;
            check.Unchecked += TaskCheck_Changed;
            row.Children.Add(check);

            if (task.DueAt.HasValue)
            {
                var dueText = new TextBlock
                {
                    Text = task.DueAt.Value.ToString("dd/MM HH:mm") + (task.Recurrence switch
                    {
                        TaskRecurrence.Daily => " · Hằng ngày",
                        TaskRecurrence.Weekly => " · Hằng tuần",
                        TaskRecurrence.Monthly => " · Hằng tháng",
                        _ => string.Empty
                    }),
                    Foreground = new SolidColorBrush(Color.FromRgb(145, 162, 190)),
                    FontSize = 12,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(8, 0, 0, 0)
                };
                DockPanel.SetDock(dueText, Dock.Right);
                row.Children.Add(dueText);
            }

            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(110, 32, 43, 61)),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(8, 3, 5, 3),
                Child = row
            };
            TaskItems.Children.Add(card);
        }

        if (tasks.Length == 0)
        {
            var message = _state.Tasks.Count == 0
                ? "Chưa có công việc. Thêm một việc nhỏ để bắt đầu."
                : "Không có công việc trong bộ lọc này.";
            TaskItems.Children.Add(new TextBlock
            {
                Text = message,
                Foreground = new SolidColorBrush(Color.FromRgb(154, 169, 193)),
                Margin = new Thickness(3, 12, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });
        }
    }

    private void TaskCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox check && check.Tag is Guid id)
        {
            var task = _state.Tasks.FirstOrDefault(item => item.Id == id);
            if (task is not null)
            {
                var result = TaskCollectionService.SetCompleted(_state.Tasks, id, check.IsChecked == true, DateTime.Now);
                if (!result.Changed) return;

                if (result.NextOccurrence is not null)
                {
                    Notify("Đã tạo lịch lặp tiếp theo",
                        $"{result.NextOccurrence.Title} · {result.NextOccurrence.DueAt:dd/MM/yyyy HH:mm}");
                }

                SaveState();
                UpdateTaskItems();
                UpdateReminderTimer();
            }
        }
    }

    private void RemoveTask_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is Guid id)
        {
            TaskCollectionService.Remove(_state.Tasks, id);
            if (_editingTaskId == id) ClearTaskEditor();
            SaveState();
            UpdateTaskItems();
            UpdateReminderTimer();
        }
    }

    // File shelf stores paths only; it never copies or moves the source files.
    private void AddFiles_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Multiselect = true, Title = "Chọn tệp để ghim vào Kệ tệp" };
        if (ShowModalDialog(() => dialog.ShowDialog(this)) == true)
            AddShelfFiles(dialog.FileNames);
    }

    private void Window_DragOver(object sender, WpfDragEventArgs e)
    {
        _draggingFileOver = e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = _draggingFileOver ? DragDropEffects.Copy : DragDropEffects.None;

        if (_draggingFileOver && !_expanded)
        {
            _expandTimer.Stop();
            _collapseTimer.Stop();
            SetExpanded(true);
        }

        e.Handled = true;
    }

    private void Window_DragLeave(object sender, WpfDragEventArgs e)
    {
        _draggingFileOver = false;
        if (!_state.PinOpen && _expanded && !IsMouseOver)
        {
            _collapseTimer.Stop();
            _collapseTimer.Start();
        }
    }

    private void Window_Drop(object sender, WpfDragEventArgs e)
    {
        _draggingFileOver = false;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            AddShelfFiles(files);
            if (!_expanded) SetExpanded(true);
            SelectPage("Shelf");
        }
    }

    private bool ShouldDeferCollapse()
        => _state.PinOpen || _modalDialogDepth > 0 || IsMouseOver || _draggingFileOver ||
           Mouse.Captured is not null || HasOpenPopup();

    private T ShowModalDialog<T>(Func<T> showDialog)
    {
        ArgumentNullException.ThrowIfNull(showDialog);
        _modalDialogDepth++;
        _collapseTimer.Stop();
        try
        {
            return showDialog();
        }
        finally
        {
            _modalDialogDepth = Math.Max(0, _modalDialogDepth - 1);
            if (_modalDialogDepth == 0 && _expanded && !_state.PinOpen && !IsMouseOver)
            {
                _collapseTimer.Stop();
                _collapseTimer.Start();
            }
        }
    }

    private bool HasOpenPopup()
    {
        foreach (var element in EnumerateVisualChildren(Shell))
        {
            if (element is System.Windows.Controls.ComboBox combo && combo.IsDropDownOpen) return true;
            if (element is DatePicker datePicker && datePicker.IsDropDownOpen) return true;
            if (element is Popup popup && popup.IsOpen) return true;
        }
        return false;
    }

    private static IEnumerable<DependencyObject> EnumerateVisualChildren(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            yield return child;
            foreach (var nested in EnumerateVisualChildren(child))
                yield return nested;
        }
    }

    private void AddShelfFiles(IEnumerable<string> files)
    {
        var changed = false;
        foreach (var path in files.Where(path => !string.IsNullOrWhiteSpace(path)))
        {
            if (_state.ShelfFiles.Contains(path, StringComparer.OrdinalIgnoreCase)) continue;
            _state.ShelfFiles.Insert(0, path);
            changed = true;
        }

        if (!changed) return;
        SaveState();
        UpdateShelfItems();
    }

    private void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new WinForms.FolderBrowserDialog
        {
            Description = "Chọn thư mục để ghim vào File Shelf",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };
        if (ShowModalDialog(() => dialog.ShowDialog()) == WinForms.DialogResult.OK)
            AddShelfFiles([dialog.SelectedPath]);
    }

    private void UpdateShelfItems()
    {
        ShelfItems.Children.Clear();
        foreach (var path in _state.ShelfFiles.ToArray())
        {
            var row = new DockPanel { LastChildFill = true };
            var remove = new Button { Content = "×", Width = 30, Tag = path, Padding = new Thickness(4), ToolTip = "Bỏ khỏi Kệ tệp" };
            remove.Click += RemoveShelf_Click;
            DockPanel.SetDock(remove, Dock.Right); row.Children.Add(remove);
            var open = new Button { Content = "Mở", Tag = path, Margin = new Thickness(3), Padding = new Thickness(8, 5, 8, 5) };
            open.Click += OpenShelf_Click;
            DockPanel.SetDock(open, Dock.Right); row.Children.Add(open);
            var trimmedPath = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var displayName = Path.GetFileName(trimmedPath);
            if (string.IsNullOrWhiteSpace(displayName)) displayName = path;
            var label = new TextBlock { Text = displayName, Foreground = new SolidColorBrush(Color.FromRgb(228, 235, 246)), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = path, Margin = new Thickness(7, 0, 5, 0) };
            row.Children.Add(label);
            var card = new Border { Background = new SolidColorBrush(Color.FromArgb(110, 32, 43, 61)), CornerRadius = new CornerRadius(9), Padding = new Thickness(4), Margin = new Thickness(0, 3, 0, 3), Child = row, Tag = path };
            card.PreviewMouseLeftButtonDown += ShelfCard_MouseDown;
            card.PreviewMouseMove += ShelfCard_MouseMove;
            ShelfItems.Children.Add(card);
        }
        if (_state.ShelfFiles.Count == 0) ShelfItems.Children.Add(new TextBlock { Text = "Thả tệp vào cửa sổ này hoặc chọn tệp để ghim vào Kệ tệp.", Foreground = new SolidColorBrush(Color.FromRgb(154, 169, 193)), Margin = new Thickness(3, 12, 0, 0), TextWrapping = TextWrapping.Wrap });
    }

    private void ShelfCard_MouseDown(object sender, MouseButtonEventArgs e) => _shelfDragStart = e.GetPosition(null);
    private void ShelfCard_MouseMove(object sender, WpfMouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || sender is not Border border || border.Tag is not string path) return;
        var current = e.GetPosition(null);
        if (Math.Abs(current.X - _shelfDragStart.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(current.Y - _shelfDragStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        DragDrop.DoDragDrop(border, new DataObject(DataFormats.FileDrop, new[] { path }), DragDropEffects.Copy);
    }

    private async void OpenShelf_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string path) return;

        if (FileExecutionPolicy.RequiresConfirmation(path))
        {
            var answer = ShowModalDialog(() => MessageBox.Show(
                this,
                $"Bạn sắp mở một tệp có thể thực thi:\n\n{path}\n\nChỉ tiếp tục nếu bạn tin tưởng tệp này.",
                "Xác nhận mở tệp", MessageBoxButton.YesNo, MessageBoxImage.Warning));
            if (answer != MessageBoxResult.Yes) return;
        }

        try
        {
            // File.Exists/Directory.Exists and ShellExecute may block on a disconnected
            // network share. Run both off the WPF dispatcher to keep input responsive.
            var opened = await Task.Run(() =>
            {
                if (!File.Exists(path) && !Directory.Exists(path)) return false;
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                return true;
            });

            if (!opened)
                Notify("Không tìm thấy mục trong Kệ tệp", "Đường dẫn có thể đã bị di chuyển hoặc xóa.");
        }
        catch (Exception ex)
        {
            CrashLogger.Write("FileShelf", ex, $"Could not open shelf item: {Path.GetFileName(path)}");
            Notify("Không mở được mục trong Kệ tệp", ex.Message);
        }
    }

    private void RemoveShelf_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string path) { _state.ShelfFiles.Remove(path); SaveState(); UpdateShelfItems(); }
    }

    // Windows status / quick actions. System page refreshes only while it is open.
    private void UpdateSystemInfo()
    {
        try
        {
            if (WinInterop.GetSystemPowerStatus(out var status))
            {
                var percent = status.BatteryLifePercent == 255 ? "Không có pin" : $"{status.BatteryLifePercent}%";
                var charging = status.ACLineStatus == 1 ? " · đang cắm sạc" : "";
                BatteryValue.Text = percent + charging;
            }
            else BatteryValue.Text = "Không khả dụng";
        }
        catch (Exception ex) { CrashLogger.Write("SystemInfo", ex, "Could not query power status."); BatteryValue.Text = "Không khả dụng"; }
        try { NetworkValue.Text = NetworkInterface.GetIsNetworkAvailable() ? "Có kết nối mạng" : "Ngoại tuyến"; }
        catch (Exception ex) { CrashLogger.Write("SystemInfo", ex, "Could not query network availability."); NetworkValue.Text = "Không khả dụng"; }
        try { CapsValue.Text = WinInterop.IsCapsLockOn() ? "Bật" : "Tắt"; }
        catch (Exception ex) { CrashLogger.Write("SystemInfo", ex, "Could not query Caps Lock."); CapsValue.Text = "Không khả dụng"; }
        KeyboardValue.Text = WinInterop.GetForegroundKeyboardLanguage();
        UpdateAudioOutput();
    }

    private void UpdateAudioOutput()
    {
        try
        {
            var audio = AudioEndpointService.GetDefaultState();
            var percent = (int)Math.Round(audio.Volume * 100, MidpointRounding.AwayFromZero);
            _audioEndpointUnavailable = false;
            _updatingVolumeSlider = true;
            VolumeSlider.IsEnabled = true;
            VolumeMuteButton.IsEnabled = true;
            VolumeSlider.Value = percent;
            AudioOutputValue.Text = audio.IsMuted ? $"{percent}% · Đang tắt tiếng" : $"{percent}%";
            VolumeMuteButton.Content = audio.IsMuted ? "Bật tiếng" : "Tắt tiếng";
        }
        catch (Exception ex)
        {
            HandleAudioEndpointFailure(ex);
        }
        finally
        {
            _updatingVolumeSlider = false;
        }
    }

    private void HandleAudioEndpointFailure(Exception ex)
    {
        _updatingVolumeSlider = true;
        VolumeSlider.IsEnabled = false;
        VolumeMuteButton.IsEnabled = false;
        AudioOutputValue.Text = "Không khả dụng";
        VolumeMuteButton.Content = "Tắt tiếng";
        if (!_audioEndpointUnavailable)
            CrashLogger.Write("Audio", ex, "Could not access the default Windows render endpoint.");
        _audioEndpointUnavailable = true;
        _updatingVolumeSlider = false;
    }

    private void VolumeSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingVolumeSlider || !IsLoaded || !VolumeSlider.IsEnabled)
            return;

        _volumeApplyTimer.Stop();
        _volumeApplyTimer.Start();
    }

    private void ApplyVolumeSliderValue()
    {
        try
        {
            AudioEndpointService.SetVolume((float)(VolumeSlider.Value / 100d));
            UpdateAudioOutput();
        }
        catch (Exception ex)
        {
            HandleAudioEndpointFailure(ex);
        }
    }

    private void AdjustOutputVolume(float delta)
    {
        try
        {
            AudioEndpointService.AdjustVolume(delta);
            UpdateAudioOutput();
        }
        catch (Exception ex)
        {
            HandleAudioEndpointFailure(ex);
            Notify("Không điều chỉnh được âm lượng", "Kiểm tra thiết bị đầu ra trong Cài đặt âm thanh của Windows.");
        }
    }

    private void VolumeUp_Click(object sender, RoutedEventArgs e) => AdjustOutputVolume(0.05f);
    private void VolumeDown_Click(object sender, RoutedEventArgs e) => AdjustOutputVolume(-0.05f);

    private void VolumeMute_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            AudioEndpointService.ToggleMute();
            UpdateAudioOutput();
        }
        catch (Exception ex)
        {
            HandleAudioEndpointFailure(ex);
            Notify("Không đổi được trạng thái tắt tiếng", "Kiểm tra thiết bị đầu ra trong Cài đặt âm thanh của Windows.");
        }
    }
    private static void OpenSettingsUri(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch (Exception ex) { CrashLogger.Write("Settings", ex, $"Could not open {uri}."); }
    }
    private void OpenSoundSettings_Click(object sender, RoutedEventArgs e) => OpenSettingsUri("ms-settings:sound");
    private void OpenDisplaySettings_Click(object sender, RoutedEventArgs e) => OpenSettingsUri("ms-settings:display");

    // Preferences / Windows integration.
    private void Startup_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loadingState || _updatingStartupCheck) return;
        SetStartup(StartupCheck.IsChecked == true);
    }

    private void SetStartup(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            var executable = Environment.ProcessPath;
            if (enabled && !string.IsNullOrWhiteSpace(executable))
                key?.SetValue("NexaIsland", $"\"{executable}\" --startup");
            else key?.DeleteValue("NexaIsland", false);
            _state.StartWithWindows = enabled;
            SyncStartupControls(enabled);
            SaveState();
        }
        catch (Exception ex)
        {
            SyncStartupControls(_state.StartWithWindows);
            CrashLogger.Write("Startup", ex);
            Notify("Không đổi được tùy chọn khởi động", ex.Message);
        }
    }

    private void SyncStartupControls(bool enabled)
    {
        _updatingStartupCheck = true;
        try
        {
            StartupCheck.IsChecked = enabled;
            var trayItem = _tray?.ContextMenuStrip?.Items
                .OfType<WinForms.ToolStripMenuItem>()
                .FirstOrDefault(item => string.Equals(item.Tag as string, "startup-setting", StringComparison.Ordinal));
            if (trayItem is not null)
                trayItem.Checked = enabled;
        }
        finally
        {
            _updatingStartupCheck = false;
        }
    }

    private void Fullscreen_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loadingState) return;
        _state.HideInFullscreen = FullscreenCheck.IsChecked == true;
        if (_state.HideInFullscreen) _fullscreenTimer.Start(); else _fullscreenTimer.Stop();
        SaveState();
    }

    private void FullscreenTimer_Tick(object? sender, EventArgs e)
    {
        if (!_state.HideInFullscreen || _hiddenByUser) return;
        var fullscreen = WinInterop.IsForegroundFullscreen();
        if (fullscreen && IsVisible)
        {
            _hiddenByFullscreen = true;
            ResetCompactStatus();
            _motion.StopTransientAnimations(_expanded);
            Hide();
            UpdatePageTimers();
        }
        else if (!fullscreen && _hiddenByFullscreen && !_hiddenByUser && !IsVisible)
        {
            _hiddenByFullscreen = false;
            SetWindowPosition();
            Show();
            Topmost = true;
            UpdatePageTimers();
        }
    }

    private void UiSize_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _loadingState) return;

        var selected = UiSizeCombo.SelectedValue?.ToString();
        if (selected is not ("Small" or "Medium" or "Large")) return;

        _state.UiSize = selected;
        SetWindowPosition();
        SaveState();
    }

    private void Theme_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _loadingState) return;
        var selected = ThemeCombo.SelectedValue?.ToString();
        if (selected is not ("Midnight" or "Aurora" or "Sunset" or "Mono" or "Light" or "WindowsAccent"))
            return;

        _state.ThemeName = selected;
        if (selected == "WindowsAccent")
        {
            // A custom accent must not override the system accent in WindowsAccent mode.
            _state.AccentHex = string.Empty;
            AccentHexBox.Clear();
            AccentPresetCombo.SelectedIndex = -1;
        }
        ApplyThemePreferences();
        SaveState();
    }

    private void AccentPreset_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _loadingState) return;
        if (!ThemeColorUtility.TryParseHex(AccentPresetCombo.SelectedValue?.ToString(), out var accent))
            return;

        _state.AccentHex = accent.ToHex();
        AccentHexBox.Text = _state.AccentHex;
        ApplyThemePreferences();
        SaveState();
    }

    private void AccentHexApply_Click(object sender, RoutedEventArgs e)
    {
        if (!ThemeColorUtility.TryParseHex(AccentHexBox.Text, out var accent))
        {
            ShowModalDialog(() => MessageBox.Show(
                this,
                "Mã màu không hợp lệ. Hãy nhập theo dạng #RRGGBB, ví dụ #6D28D9.",
                "Màu nhấn", MessageBoxButton.OK, MessageBoxImage.Information));
            AccentHexBox.Focus();
            return;
        }

        _state.AccentHex = accent.ToHex();
        AccentHexBox.Text = _state.AccentHex;
        ApplyThemePreferences();
        SaveState();
    }

    private void AccentHexReset_Click(object sender, RoutedEventArgs e)
    {
        _state.AccentHex = string.Empty;
        AccentHexBox.Clear();
        AccentPresetCombo.SelectedIndex = -1;
        ApplyThemePreferences();
        SaveState();
    }

    private void SurfaceOpacity_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded || _loadingState) return;
        _state.SurfaceOpacityPercent = Math.Clamp((int)Math.Round(SurfaceOpacitySlider.Value), 60, 100);
        OpacityValueLabel.Text = $"{_state.SurfaceOpacityPercent}%";
        try
        {
            ThemeService.ApplySurfaceOpacity(System.Windows.Application.Current, _state.SurfaceOpacityPercent);
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Theme", ex, "Could not update surface opacity while dragging the slider.");
        }
    }

    private void SurfaceOpacity_MouseUp(object sender, MouseButtonEventArgs e) => SaveState();
    private void SurfaceOpacity_KeyUp(object sender, System.Windows.Input.KeyEventArgs e) => SaveState();

    private void ReducedMotion_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loadingState) return;
        _state.ReducedMotion = ReducedMotionCheck.IsChecked == true;
        if (_state.ReducedMotion)
        {
            _motion.StopTransientAnimations(_expanded);
            SetWindowPosition();
        }
        else
        {
            UpdatePageTimers();
        }
        SaveState();
    }

    private void PinOpen_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loadingState) return;
        _state.PinOpen = PinOpenCheck.IsChecked == true;
        if (_state.PinOpen)
        {
            _expandTimer.Stop();
            _collapseTimer.Stop();
            SetExpanded(true);
        }
        else if (_expanded && !IsMouseOver)
        {
            _collapseTimer.Stop();
            _collapseTimer.Start();
        }
        SaveState();
    }

    private void ApplyThemePreferences()
    {
        try
        {
            ThemeService.Apply(System.Windows.Application.Current, _state.ThemeName, _state.AccentHex, _state.SurfaceOpacityPercent);
            UpdateNavigationState();
            ApplyGlassStyle();
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Theme", ex, "Could not apply the selected theme; the default theme remains active.");
            Notify("Không áp dụng được giao diện", "Nexa đã giữ bảng màu an toàn. Hãy kiểm tra nhật ký để biết thêm chi tiết.");
        }
    }

    private void GlassStyle_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _loadingState) return;

        var selectedStyle = GlassStyleCombo.SelectedValue?.ToString();
        if (!IsValidGlassStyle(selectedStyle)) return;

        _state.GlassStyle = selectedStyle!;
        ApplyGlassStyle();
        SaveState();
    }

    private void ApplyGlassStyle()
    {
        var style = IsValidGlassStyle(_state.GlassStyle) ? _state.GlassStyle : "Acrylic";
        var handle = new WindowInteropHelper(this).Handle;
        var nativeBackdropApplied = GlassBackdropService.TryApply(handle, style);

        // Keep native DWM material visible while retaining a stable smoked-black fallback.
        var alpha = style switch
        {
            "Acrylic" when nativeBackdropApplied => (byte)0x28,
            "Mica" when nativeBackdropApplied => (byte)0x35,
            "Acrylic" => (byte)0xCC,
            "Mica" => (byte)0xD6,
            _ => (byte)0xE8
        };
        var baseBrush = (SolidColorBrush)FindResource("WindowBaseBrush");
        Shell.Background = new SolidColorBrush(Color.FromArgb(
            alpha, baseBrush.Color.R, baseBrush.Color.G, baseBrush.Color.B));

        GlassStatusText.Text = style switch
        {
            "Acrylic" when nativeBackdropApplied => "Đang dùng Desktop Acrylic của Windows 11 22H2+. Độ trong suốt còn tùy cài đặt hiệu ứng hệ thống.",
            "Mica" when nativeBackdropApplied => "Đang dùng Mica của Windows 11 22H2+. Windows 10 sẽ dùng nền đen kính thay thế.",
            "Acrylic" => "DWM Acrylic không khả dụng; Nexa dùng nền đen khói trong suốt có độ tương phản cao.",
            "Mica" => "DWM Mica không khả dụng; Nexa dùng nền đen khói thay thế.",
            _ => "Hiệu ứng kính đã tắt; Nexa giữ nền đen trung tính để nội dung dễ đọc."
        };
    }

    private static bool IsValidGlassStyle(string? style)
        => style is "Acrylic" or "Mica" or "None";

    private void OpenDataFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NexaIsland");
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            CrashLogger.Write("DataFolder", ex);
            Notify("Không mở được thư mục dữ liệu", ex.Message);
        }
    }

    private static bool IsValidPage(string? page) => page is "Music" or "Lyrics" or "Focus" or "Water" or "Tasks" or "Shelf" or "System" or "Settings";

    private void Quit_Click(object sender, RoutedEventArgs e) => QuitApplication();
}
