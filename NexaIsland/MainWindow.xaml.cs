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
using NexaIsland.Core.Presentation;
using NexaIsland.Core.Theming;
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
    private bool _startupWarningShown;
    private bool _updatingVolumeSlider;
    private bool _audioEndpointUnavailable;
    private int _previousLyricIndex = -1;
    private CancellationTokenSource? _lyricsCancellation;
    private string _requestedLyricsTrack = "";
    private HwndSource? _windowSource;
    private Storyboard? _morphStoryboard;
    private Storyboard? _pageStoryboard;
    private Storyboard? _staggerStoryboard;
    private Storyboard? _musicPulseStoryboard;
    private Storyboard? _statusStoryboard;
    private bool _isMorphing;
    private bool _isFileDragOver;

    public bool StartHidden { get; set; }

    public MainWindow()
    {
        InitializeComponent();
        SizeChanged += MainWindow_SizeChanged;
        _expandTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(120) };
        _expandTimer.Tick += (_, _) => { _expandTimer.Stop(); SetExpanded(true); };
        _collapseTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(450) };
        _collapseTimer.Tick += (_, _) => { _collapseTimer.Stop(); if (!IsMouseOver && !_state.PinOpen && !HasOpenFlyout() && !_isFileDragOver) SetExpanded(false); };
        _mediaProgressTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
        _mediaProgressTimer.Tick += (_, _) => UpdateMediaProgress();
        _notificationTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(4) };
        _notificationTimer.Tick += (_, _) =>
        {
            _notificationTimer.Stop();
            _notificationActive = false;
            CompactStatus.Text = _media.Current.IsPlaying ? $"♫ {Shorten(_media.Current.Title, 30)}" : "Sẵn sàng · gọn nhẹ";
            CompactStatus.Opacity = 1;
            CompactStatus.RenderTransform = Transform.Identity;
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
        SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;
        SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
        SystemParameters.StaticPropertyChanged += SystemParameters_StaticPropertyChanged;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        // The tray is initialized before optional integrations so there is always
        // a discoverable way to restore or quit the process when startup continues.
        InitializeTray();

        try
        {
            try
            {
                _state = _store.Load();
            }
            catch (Exception ex)
            {
                _state = new IslandState();
                CrashLogger.Write("Storage", ex, "Could not load settings; starting with safe defaults.");
                ShowStartupWarningOnce("Không đọc được thiết lập. Nexa sẽ dùng cấu hình mặc định; dữ liệu cũ vẫn được giữ nguyên nếu có thể.");
            }

            _state.FocusSession ??= new FocusSessionState();
            _loadingState = true;
            try
            {
                StartupCheck.IsChecked = _state.StartWithWindows;
                VersionLabel.Text = $"NEXA  ·  {AppVersion.Display}";
                FullscreenCheck.IsChecked = _state.HideInFullscreen;
                WaterReminderCheck.IsChecked = _state.WaterRemindersEnabled;
                GlassStyleCombo.SelectedValue = IsValidGlassStyle(_state.GlassStyle) ? _state.GlassStyle : "Acrylic";
                _state.GlassStyle = GlassStyleCombo.SelectedValue?.ToString() ?? "Acrylic";
                UiSizeCombo.SelectedValue = _state.UiSize is "Small" or "Medium" or "Large" ? _state.UiSize : "Medium";
                _state.UiSize = UiSizeCombo.SelectedValue?.ToString() ?? "Medium";
                ThemeCombo.SelectedValue = ThemeCatalog.Normalize(_state.ThemeName);
                _state.ThemeName = ThemeCombo.SelectedValue?.ToString() ?? "Midnight";
                AccentHexInput.Text = _state.AccentColorOverride;
                SurfaceOpacitySlider.Value = Math.Clamp(_state.SurfaceOpacityPercent, 60, 100);
                SurfaceOpacityValue.Text = $"{_state.SurfaceOpacityPercent}%";
                ReduceMotionCheck.IsChecked = _state.ReduceMotion;
                PinOpenButton.Content = _state.PinOpen ? "Đã ghim" : "Ghim";
                PinOpenButton.ToolTip = _state.PinOpen ? "Bỏ ghim để tự thu gọn" : "Giữ bảng điều khiển luôn mở";
                PopulateMonitorSelector();
                _currentPage = IsValidPage(_state.LastPage) ? _state.LastPage : "Music";
            }
            finally
            {
                _loadingState = false;
            }

            FocusMinutesInput.Text = _state.FocusMinutes.ToString();
            BreakMinutesInput.Text = _state.BreakMinutes.ToString();
            WaterGoalInput.Text = _state.WaterGoalMl.ToString();
            WaterBottleInput.Text = _state.WaterBottleMl.ToString();
            WaterReminderStartInput.Text = _state.WaterReminderStart.ToString("HH:mm");
            WaterReminderEndInput.Text = _state.WaterReminderEnd.ToString("HH:mm");
            WaterReminderIntervalCombo.SelectedValue = _state.WaterReminderIntervalMinutes.ToString();

            SetWindowPosition();
            var windowHandle = new WindowInteropHelper(this).Handle;
            RunStartupStep("Theme", ApplyThemeFromState);
            RunStartupStep("WinGlass", ApplyGlassStyle);
            _windowSource = HwndSource.FromHwnd(windowHandle);
            _windowSource?.AddHook(WindowMessageHook);

            RunStartupStep("Water", UpdateWaterView);
            RunStartupStep("Tasks", UpdateTaskItems);
            RunStartupStep("FileShelf", UpdateShelfItems);
            RunStartupStep("SystemInfo", UpdateSystemInfo);
            RunStartupStep("Reminders", UpdateReminderTimer);
            RunStartupStep("Focus", RestoreFocusSession);

            if (_state.HideInFullscreen && !StartHidden)
                _fullscreenTimer.Start();

            if (StartHidden)
            {
                _hiddenByUser = true;
                Hide();
                Opacity = 1;
                _fullscreenTimer.Stop();
            }
            else
            {
                // A first interactive launch must never remain transparent or hidden.
                Opacity = 1;
                WindowState = WindowState.Normal;
                Show();
                SetExpanded(_state.PinOpen);
                SetWindowPosition();
            }

            // Media Session is optional. Its service already degrades to an empty
            // snapshot when WinRT is unavailable; keep a second guard at the UI boundary.
            try
            {
                await _media.StartAsync();
            }
            catch (Exception ex)
            {
                CrashLogger.Write("Media", ex, "Media integration was disabled during startup.");
                ShowStartupWarningOnce("Không khởi tạo được điều khiển nhạc. Các tính năng còn lại vẫn có thể sử dụng.");
            }

            RunStartupStep("MediaUI", () => UpdateMedia(_media.Current));
            RunStartupStep("PageTimers", UpdatePageTimers);
        }
        catch (Exception ex)
        {
            _loadingState = false;
            CrashLogger.Write("Startup", ex, "A startup step failed; keeping the application in safe mode.");
            ShowStartupWarningOnce("Một phần khởi tạo Nexa gặp lỗi. Ứng dụng sẽ tiếp tục ở chế độ an toàn; hãy mở thư mục nhật ký để xem chi tiết.");

            try
            {
                InitializeTray();
                Opacity = 1;
                if (StartHidden)
                {
                    _hiddenByUser = true;
                    Hide();
                }
                else
                {
                    _hiddenByUser = false;
                    _hiddenByFullscreen = false;
                    _expanded = false;
                    Width = 460;
                    Height = 66;
                    WindowState = WindowState.Normal;
                    Show();
                    Topmost = true;
                    SetWindowPosition();
                }
            }
            catch (Exception fallbackException)
            {
                CrashLogger.Write("StartupFallback", fallbackException, "Could not restore the safe compact window.");
            }
        }
    }

    private void RunStartupStep(string category, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            CrashLogger.Write(category, ex, "Optional startup feature was disabled; continuing with the rest of the application.");
            ShowStartupWarningOnce($"Một tính năng ({category}) không thể khởi tạo. Nexa vẫn tiếp tục chạy.");
        }
    }

    private void ShowStartupWarningOnce(string message)
    {
        if (_startupWarningShown)
            return;

        _startupWarningShown = true;
        try
        {
            MessageBox.Show(
                $"{message}\n\nNhật ký: {CrashLogger.CurrentLogPath}",
                "Nexa Island", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            CrashLogger.Write("StartupWarning", ex, "Could not display the startup warning dialog.");
        }
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WmDpiChanged = 0x02E0;
        if (message == WmDpiChanged)
            Dispatcher.BeginInvoke(new Action(SetWindowPosition), DispatcherPriority.Loaded);
        return IntPtr.Zero;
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

    private void UiSize_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _loadingState)
            return;

        var selected = UiSizeCombo.SelectedValue?.ToString();
        if (selected is not ("Small" or "Medium" or "Large"))
            return;

        _state.UiSize = selected;
        SetWindowPosition();
        SaveState();
    }

    private WinForms.Screen? GetSelectedScreen() =>
        WinForms.Screen.AllScreens.FirstOrDefault(candidate =>
            string.Equals(candidate.DeviceName, _state.PreferredMonitorDeviceName, StringComparison.OrdinalIgnoreCase))
        ?? WinForms.Screen.PrimaryScreen;

    private IslandWindowSize GetWindowTargetSize(bool expanded)
    {
        var screen = GetSelectedScreen();
        if (screen is null)
            return expanded ? new IslandWindowSize(760, 470) : new IslandWindowSize(460, 66);

        var bounds = screen.WorkingArea;
        var dpi = WinInterop.GetDpiScaleForBounds(bounds);
        var uiScale = IslandSizingPolicy.GetUiScale(_state.UiSize);
        var sizes = IslandSizingPolicy.Calculate(
            bounds.Width / dpi.X / uiScale,
            bounds.Height / dpi.Y / uiScale);

        // Apply one transform so type, controls and spacing scale together.
        Shell.LayoutTransform = Math.Abs(uiScale - 1d) < 0.001
            ? Transform.Identity
            : new ScaleTransform(uiScale, uiScale);

        var target = expanded ? sizes.Expanded : sizes.Compact;
        return new IslandWindowSize(target.Width * uiScale, target.Height * uiScale);
    }

    private void CenterWindowOnSelectedMonitor()
    {
        var screen = GetSelectedScreen();
        if (screen is null)
            return;

        var bounds = screen.WorkingArea;
        var dpi = WinInterop.GetDpiScaleForBounds(bounds);
        var handle = new WindowInteropHelper(this).Handle;
        if (WinInterop.TryCenterWindowOnMonitor(handle, bounds, Width, Height, dpi.X, dpi.Y))
            return;

        Left = Math.Max(0, (SystemParameters.PrimaryScreenWidth - Width) / 2);
        Top = 0;
    }

    private void SetWindowPosition()
    {
        try
        {
            var target = GetWindowTargetSize(_expanded);
            Width = target.Width;
            Height = target.Height;
            if (IsLoaded || IsVisible)
                CenterWindowOnSelectedMonitor();
        }
        catch (Exception ex)
        {
            CrashLogger.Write("WindowPosition", ex, "Could not calculate target-monitor placement; using primary-screen fallback.");
            Left = Math.Max(0, (SystemParameters.PrimaryScreenWidth - Width) / 2);
            Top = 0;
        }
    }

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!_isMorphing || !IsLoaded)
            return;

        try { CenterWindowOnSelectedMonitor(); }
        catch (Exception ex) { CrashLogger.Write("WindowPosition", ex, "Could not keep the island centered during its transition."); }
    }

    private bool ShouldAnimateMotion =>
        !_state.ReduceMotion && SystemParameters.ClientAreaAnimation && IsLoaded && IsVisible;

    private void SetExpanded(bool expanded)
    {
        _collapseTimer.Stop();
        if (_expanded == expanded)
        {
            UpdatePageTimers();
            UpdateMusicPulse();
            return;
        }

        if (!expanded)
        {
            _pageStoryboard?.Stop(this);
            _staggerStoryboard?.Stop(this);
            _musicPulseStoryboard?.Stop(this);
            _pageStoryboard = null;
            _staggerStoryboard = null;
            _musicPulseStoryboard = null;

            foreach (var page in new FrameworkElement[]
            {
                PageMusic, PageLyrics, PageFocus, PageWater,
                PageTasks, PageShelf, PageSystem, PageSettings
            })
            {
                page.Opacity = 1;
                page.RenderTransform = Transform.Identity;
            }

            foreach (var element in TaskItems.Children.OfType<UIElement>()
                .Concat(ShelfItems.Children.OfType<UIElement>()))
            {
                element.Opacity = 1;
                element.RenderTransform = Transform.Identity;
            }
        }

        var currentWidth = Width;
        var currentHeight = Height;
        _morphStoryboard?.Stop(this);
        _morphStoryboard = null;
        Width = currentWidth;
        Height = currentHeight;

        var target = GetWindowTargetSize(expanded);
        _expanded = expanded;
        if (expanded)
        {
            ExpandedArea.Visibility = Visibility.Visible;
            ExpandedArea.Opacity = ShouldAnimateMotion ? 0 : 1;
            SelectPage(_currentPage);
        }

        if (!ShouldAnimateMotion)
        {
            Width = target.Width;
            Height = target.Height;
            Shell.CornerRadius = expanded ? new CornerRadius(18) : new CornerRadius(24);
            if (!expanded)
            {
                ExpandedArea.Visibility = Visibility.Collapsed;
                ExpandedArea.Opacity = 1;
            }
            SetWindowPosition();
        }
        else
        {
            _isMorphing = true;
            var storyboard = IslandMotion.CreateMorph(this, Shell, ExpandedArea, target, expanded);
            Width = target.Width;
            Height = target.Height;
            _morphStoryboard = storyboard;
            storyboard.Completed += (_, _) =>
            {
                _isMorphing = false;
                Shell.CornerRadius = expanded ? new CornerRadius(18) : new CornerRadius(24);
                if (expanded)
                {
                    ExpandedArea.Opacity = 1;
                }
                else
                {
                    ExpandedArea.Visibility = Visibility.Collapsed;
                    ExpandedArea.Opacity = 1;
                }

                CenterWindowOnSelectedMonitor();
                _morphStoryboard = null;
                UpdatePageTimers();
                UpdateMusicPulse();
            };
            storyboard.Begin(this, HandoffBehavior.SnapshotAndReplace, true);
        }

        UpdatePageTimers();
        UpdateMusicPulse();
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
        if (_state.PinOpen || HasOpenFlyout() || _isFileDragOver)
            return;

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
        StopTransientAnimations();
        Hide();
        UpdatePageTimers();
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string page) SelectPage(page);
    }

    private void AnimateButtonScale(Button button, double target)
    {
        if (button.RenderTransform is not ScaleTransform)
        {
            button.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
            button.RenderTransform = new ScaleTransform(1, 1);
        }

        var transform = (ScaleTransform)button.RenderTransform;
        if (!ShouldAnimateMotion)
        {
            transform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            transform.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            transform.ScaleX = 1;
            transform.ScaleY = 1;
            return;
        }

        var duration = TimeSpan.FromMilliseconds(target < 1 ? 75 : 115);
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        transform.BeginAnimation(ScaleTransform.ScaleXProperty,
            new DoubleAnimation(transform.ScaleX, target, duration) { EasingFunction = easing });
        transform.BeginAnimation(ScaleTransform.ScaleYProperty,
            new DoubleAnimation(transform.ScaleY, target, duration) { EasingFunction = easing });
    }

    private void Button_MouseEnter(object sender, WpfMouseEventArgs e)
    {
        if (sender is Button button)
            AnimateButtonScale(button, 1.015);
    }

    private void Button_MouseLeave(object sender, WpfMouseEventArgs e)
    {
        if (sender is Button button)
            AnimateButtonScale(button, 1);
    }

    private void Button_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Button button)
            AnimateButtonScale(button, 0.985);
    }

    private void Button_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is Button button)
            AnimateButtonScale(button, button.IsMouseOver ? 1.015 : 1);
    }

    private void PinOpen_Click(object sender, RoutedEventArgs e)
    {
        _state.PinOpen = !_state.PinOpen;
        PinOpenButton.Content = _state.PinOpen ? "Đã ghim" : "Ghim";
        PinOpenButton.ToolTip = _state.PinOpen ? "Bỏ ghim để tự thu gọn" : "Giữ bảng điều khiển luôn mở";
        if (_state.PinOpen)
            SetExpanded(true);
        SaveState();
    }

    private void ReduceMotion_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loadingState)
            return;

        _state.ReduceMotion = ReduceMotionCheck.IsChecked == true;
        if (_state.ReduceMotion)
            StopTransientAnimations();
        else
            UpdateMusicPulse();

        SaveState();
    }

    private void SelectPage(string page)
    {
        if (!IsValidPage(page)) page = "Music";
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
        UpdateNavigationState();

        var activePage = GetPageElement(page);
        _pageStoryboard?.Stop(this);
        _staggerStoryboard?.Stop(this);
        _pageStoryboard = null;
        _staggerStoryboard = null;
        if (ShouldAnimateMotion && _expanded && activePage is not null)
        {
            var pageStoryboard = IslandMotion.CreatePageEnter(activePage);
            _pageStoryboard = pageStoryboard;
            pageStoryboard.Completed += (_, _) =>
            {
                activePage.Opacity = 1;
                activePage.RenderTransform = Transform.Identity;
                _pageStoryboard = null;
            };
            pageStoryboard.Begin(this, HandoffBehavior.SnapshotAndReplace, true);

            var staggered = page switch
            {
                "Tasks" => IslandMotion.CreateStaggeredEntrance(TaskItems.Children.OfType<UIElement>()),
                "Shelf" => IslandMotion.CreateStaggeredEntrance(ShelfItems.Children.OfType<UIElement>()),
                _ => null
            };
            if (staggered is not null)
            {
                _staggerStoryboard = staggered;
                staggered.Completed += (_, _) =>
                {
                    var elements = page == "Tasks"
                        ? TaskItems.Children.OfType<UIElement>()
                        : ShelfItems.Children.OfType<UIElement>();
                    foreach (var element in elements)
                    {
                        element.Opacity = 1;
                        element.RenderTransform = Transform.Identity;
                    }
                    _staggerStoryboard = null;
                };
                staggered.Begin(this, HandoffBehavior.SnapshotAndReplace, true);
            }
        }
        else if (activePage is not null)
        {
            activePage.Opacity = 1;
            activePage.RenderTransform = Transform.Identity;
        }

        if (page == "System") UpdateSystemInfo();
        if (page == "Music") UpdateMedia(_media.Current);
        UpdatePageTimers();
        UpdateMusicPulse();
    }

    private FrameworkElement? GetPageElement(string page) => page switch
    {
        "Music" => PageMusic,
        "Lyrics" => PageLyrics,
        "Focus" => PageFocus,
        "Water" => PageWater,
        "Tasks" => PageTasks,
        "Shelf" => PageShelf,
        "System" => PageSystem,
        "Settings" => PageSettings,
        _ => null
    };

    private bool HasOpenFlyout() =>
        ComponentDispatcher.IsThreadModal ||
        ThemeCombo.IsDropDownOpen ||
        MonitorCombo.IsDropDownOpen ||
        UiSizeCombo.IsDropDownOpen ||
        GlassStyleCombo.IsDropDownOpen ||
        WaterReminderIntervalCombo.IsDropDownOpen ||
        TaskFilterCombo.IsDropDownOpen ||
        TaskRecurrenceCombo.IsDropDownOpen ||
        (Keyboard.FocusedElement is System.Windows.Controls.ComboBox focusedCombo && focusedCombo.IsDropDownOpen) ||
        HasActiveInputFocus();

    private bool HasActiveInputFocus()
    {
        if (!IsActive || Keyboard.FocusedElement is not DependencyObject focused)
            return false;

        return focused is System.Windows.Controls.Primitives.TextBoxBase
            or System.Windows.Controls.PasswordBox
            or System.Windows.Controls.ComboBox
            or System.Windows.Controls.DatePicker
            or System.Windows.Controls.Slider;
    }

    private void StopTransientAnimations()
    {
        _morphStoryboard?.Stop(this);
        _pageStoryboard?.Stop(this);
        _staggerStoryboard?.Stop(this);
        _musicPulseStoryboard?.Stop(this);
        _statusStoryboard?.Stop(this);
        _morphStoryboard = null;
        _pageStoryboard = null;
        _staggerStoryboard = null;
        _musicPulseStoryboard = null;
        _statusStoryboard = null;
        _isMorphing = false;

        // Stop() removes clocks but retains the base values set before Begin().
        // Restore every animated surface so reduced-motion can be enabled mid-transition.
        foreach (var page in new FrameworkElement[]
        {
            PageMusic, PageLyrics, PageFocus, PageWater,
            PageTasks, PageShelf, PageSystem, PageSettings
        })
        {
            page.Opacity = 1;
            page.RenderTransform = Transform.Identity;
        }

        foreach (var element in TaskItems.Children.OfType<UIElement>()
            .Concat(ShelfItems.Children.OfType<UIElement>()))
        {
            element.Opacity = 1;
            element.RenderTransform = Transform.Identity;
        }

        foreach (var button in FindVisualButtons(this))
        {
            if (button.RenderTransform is not ScaleTransform buttonScale)
                continue;

            buttonScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            buttonScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            buttonScale.ScaleX = 1;
            buttonScale.ScaleY = 1;
        }

        if (BrandMark.RenderTransform is ScaleTransform scale)
        {
            scale.ScaleX = 1;
            scale.ScaleY = 1;
        }

        CompactStatus.Opacity = 1;
        CompactStatus.RenderTransform = Transform.Identity;
        Shell.CornerRadius = _expanded ? new CornerRadius(18) : new CornerRadius(24);
        ExpandedArea.Opacity = 1;
        Width = GetWindowTargetSize(_expanded).Width;
        Height = GetWindowTargetSize(_expanded).Height;
        if (IsLoaded)
            CenterWindowOnSelectedMonitor();
    }

    private static IEnumerable<Button> FindVisualButtons(DependencyObject parent)
    {
        if (parent is not Visual)
            yield break;

        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is Button button)
                yield return button;

            foreach (var nested in FindVisualButtons(child))
                yield return nested;
        }
    }

    private void UpdateMusicPulse()
    {
        var shouldPulse = ShouldAnimateMotion && _expanded &&
            _currentPage == "Music" && _media.Current.IsPlaying;

        if (!shouldPulse)
        {
            _musicPulseStoryboard?.Stop(this);
            _musicPulseStoryboard = null;
            return;
        }

        if (_musicPulseStoryboard is not null)
            return;

        _musicPulseStoryboard = IslandMotion.CreateMarkPulse(BrandMark);
        _musicPulseStoryboard.Begin(this, HandoffBehavior.SnapshotAndReplace, true);
    }

    private void UpdateNavigationState()
    {
        if (NavItems is null) return;

        foreach (var button in NavItems.Children.OfType<Button>())
        {
            var isSelected = string.Equals(button.Tag as string, _currentPage, StringComparison.Ordinal);
            button.Background = isSelected
                ? (System.Windows.Media.Brush)FindResource("NavigationSelectedBrush")
                : System.Windows.Media.Brushes.Transparent;
            button.BorderBrush = isSelected
                ? (System.Windows.Media.Brush)FindResource("NavigationSelectedBorderBrush")
                : System.Windows.Media.Brushes.Transparent;
            button.Foreground = isSelected
                ? (System.Windows.Media.Brush)FindResource("AccentBrush")
                : (System.Windows.Media.Brush)FindResource("MutedTextBrush");
        }
    }

    private void UpdatePageTimers()
    {
        var pageIsVisible = _expanded && IsVisible;
        if (pageIsVisible && _currentPage == "Lyrics" && _lyricLines.Count > 0) _lyricsTimer.Start();
        else _lyricsTimer.Stop();

        if (pageIsVisible && _currentPage == "System") _systemTimer.Start();
        else _systemTimer.Stop();

        if (pageIsVisible && _currentPage == "Music" && _media.Current.IsPlaying) _mediaProgressTimer.Start();
        else _mediaProgressTimer.Stop();

        UpdateFocusTimerCadence();
        UpdateMusicPulse();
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
        if (_tray is not null)
            return;

        DrawingIcon? trayIcon = null;
        try
        {
            try
            {
                using var stream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/nexa.ico"))?.Stream
                    ?? throw new InvalidOperationException("The embedded tray icon resource is missing.");
                trayIcon = new DrawingIcon(stream);
            }
            catch (Exception iconException)
            {
                CrashLogger.Write("Tray", iconException, "The Nexa icon could not be loaded; using the Windows application icon.");
                trayIcon = (DrawingIcon)System.Drawing.SystemIcons.Application.Clone();
            }

            _tray = new WinForms.NotifyIcon
            {
                Icon = trayIcon,
                Text = "Nexa Island",
                Visible = true
            };
            _tray.DoubleClick += (_, _) => ShowFromTray();

            var menu = new WinForms.ContextMenuStrip();
            menu.Items.Add("Mở Nexa Island", null, (_, _) => ShowFromTray());
            menu.Items.Add("Ẩn xuống khay", null, (_, _) => HideFromTray());
            menu.Items.Add("Cài đặt", null, (_, _) => ShowSettingsFromTray());
            menu.Items.Add("Mở thư mục nhật ký", null, (_, _) => OpenLogFolderFromTray());
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add("Thoát", null, (_, _) => QuitApplication());
            _tray.ContextMenuStrip = menu;
        }
        catch (Exception ex)
        {
            if (_tray is not null)
            {
                try
                {
                    _tray.Visible = false;
                    _tray.Dispose();
                }
                catch (Exception cleanupException)
                {
                    CrashLogger.Write("Tray", cleanupException, "Could not clean up a partially initialized tray icon.");
                }
                _tray = null;
            }

            trayIcon?.Dispose();
            CrashLogger.Write("Tray", ex, "System tray initialization failed; keeping the window visible.");
            ShowStartupWarningOnce("Không tạo được biểu tượng khay hệ thống. Hãy giữ cửa sổ Nexa đang hiển thị để quản lý ứng dụng.");
        }
    }

    private void HideFromTray()
    {
        if (_tray is null)
            return;

        _hiddenByUser = true;
        _fullscreenTimer.Stop();
        StopTransientAnimations();
        Hide();
        UpdatePageTimers();
    }

    private void ShowSettingsFromTray()
    {
        ShowFromActivation();
        SelectPage("Settings");
        SetExpanded(true);
    }

    private static void OpenLogFolderFromTray()
    {
        try
        {
            var path = Path.GetDirectoryName(CrashLogger.CurrentLogPath)
                ?? throw new InvalidOperationException("Log directory path is unavailable.");
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Tray", ex, "Could not open the log folder.");
            MessageBox.Show("Không mở được thư mục nhật ký của Nexa Island.", "Nexa Island",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ShowFromTray() => ShowFromActivation();

    public void ShowFromActivation()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(new Action(ShowFromActivation));
            return;
        }

        _hiddenByUser = false;
        _hiddenByFullscreen = false;
        Show();
        WindowState = WindowState.Normal;
        Topmost = true;
        Activate();
        if (_state.HideInFullscreen) _fullscreenTimer.Start();
        SetExpanded(_state.PinOpen);
        UpdatePageTimers();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (!_reallyExit && _tray is not null)
        {
            e.Cancel = true;
            StopTransientAnimations();
            Hide();
            return;
        }
        // If tray creation failed, closing the window must still let the user exit.
        _reallyExit = true;
        if (_cleanedUp) return;
        _cleanedUp = true;
        SaveState();
        SystemEvents.SessionEnding -= SystemEvents_SessionEnding;
        SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
        SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
        SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
        SystemParameters.StaticPropertyChanged -= SystemParameters_StaticPropertyChanged;
        _windowSource?.RemoveHook(WindowMessageHook);
        _windowSource = null;
        StopTransientAnimations();
        _expandTimer.Stop(); _collapseTimer.Stop(); _focusTimer.Stop(); _reminderTimer.Stop();
        _fullscreenTimer.Stop(); _lyricsTimer.Stop(); _systemTimer.Stop(); _mediaProgressTimer.Stop(); _notificationTimer.Stop(); _volumeApplyTimer.Stop();
        _lyricsCancellation?.Cancel();
        _lyricsCancellation?.Dispose();
        _media.Changed -= Media_Changed;
        _media.Dispose();
        if (_tray is not null)
        {
            _tray.Visible = false;
            var trayIcon = _tray.Icon;
            _tray.Dispose();
            trayIcon?.Dispose();
            _tray = null;
        }
    }

    public void PrepareForShutdown() => _reallyExit = true;

    private void QuitApplication()
    {
        _reallyExit = true;
        Close();
    }

    private void SystemEvents_UserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (Dispatcher.HasShutdownStarted)
            return;

        // Includes Accessibility/Color changes: High Contrast must override every palette,
        // and the user's saved palette must be restored when High Contrast is turned off.
        Dispatcher.BeginInvoke(new Action(() =>
        {
            RunStartupStep("WindowsAppearance", ApplyThemeFromState);
            UpdateNavigationState();
        }), DispatcherPriority.Background);
    }

    private void SystemEvents_PowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.Resume || Dispatcher.HasShutdownStarted)
            return;

        Dispatcher.BeginInvoke(new Action(() =>
        {
            RunStartupStep("ResumePosition", SetWindowPosition);
            RunStartupStep("ResumeSystem", UpdateSystemInfo);
            RunStartupStep("ResumeReminders", UpdateReminderTimer);
            RunStartupStep("ResumeFocus", RestoreFocusSession);
            RunStartupStep("ResumeMedia", () => _ = _media.RefreshAsync());

            if (_state.HideInFullscreen && !_hiddenByUser)
                _fullscreenTimer.Start();

            UpdatePageTimers();
        }), DispatcherPriority.Background);
    }

    private void SystemParameters_StaticPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(SystemParameters.ClientAreaAnimation) or nameof(SystemParameters.HighContrast)) ||
            Dispatcher.HasShutdownStarted)
            return;

        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (e.PropertyName == nameof(SystemParameters.HighContrast))
            {
                RunStartupStep("HighContrastTheme", ApplyThemeFromState);
                UpdateNavigationState();
            }

            if (!SystemParameters.ClientAreaAnimation)
                StopTransientAnimations();
            else
            {
                UpdatePageTimers();
                UpdateMusicPulse();
            }
        }), DispatcherPriority.Background);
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
        if (ShouldAnimateMotion)
        {
            _statusStoryboard?.Stop(this);
            _statusStoryboard = IslandMotion.CreateStatusEntrance(CompactStatus);
            _statusStoryboard.Completed += (_, _) =>
            {
                CompactStatus.Opacity = 1;
                CompactStatus.RenderTransform = Transform.Identity;
                _statusStoryboard = null;
            };
            _statusStoryboard.Begin(this, HandoffBehavior.SnapshotAndReplace, true);
        }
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
        PlaybackSource.Text = string.IsNullOrWhiteSpace(snapshot.Source) ? "Windows Media Session" : snapshot.Source;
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
        UpdateMusicPulse();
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
            {
                var target = Math.Clamp(position.TotalSeconds, 0, duration.TotalSeconds);
                if (ShouldAnimateMotion)
                {
                    SeekSlider.BeginAnimation(Slider.ValueProperty, new DoubleAnimation(
                        SeekSlider.Value, target, TimeSpan.FromMilliseconds(360))
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    });
                }
                else
                {
                    SeekSlider.BeginAnimation(Slider.ValueProperty, null);
                    SeekSlider.Value = target;
                }
            }
        }
        MediaPosition.Text = FormatTime(position);
    }

    private static string FormatTime(TimeSpan time) => $"{(int)time.TotalMinutes}:{Math.Max(0, time.Seconds):00}";
    private static string Shorten(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";

    private async Task RunMediaActionAsync(Func<Task> action, string operation)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Media", ex, $"Media operation failed: {operation}.");
            Notify("Không thực hiện được thao tác nhạc", "Kiểm tra ứng dụng phát nhạc hoặc trạng thái Windows Media Session.");
        }
    }

    private async void PlayPause_Click(object sender, RoutedEventArgs e) =>
        await RunMediaActionAsync(_media.TogglePlayPauseAsync, "play/pause");

    private async void Previous_Click(object sender, RoutedEventArgs e) =>
        await RunMediaActionAsync(_media.PreviousAsync, "previous track");

    private async void Next_Click(object sender, RoutedEventArgs e) =>
        await RunMediaActionAsync(_media.NextAsync, "next track");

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
            await RunMediaActionAsync(() => _media.SeekAsync(target), "keyboard seek");
            return;
        }

        if (Keyboard.Modifiers != ModifierKeys.None)
            return;

        switch (e.Key)
        {
            case Key.Space when Keyboard.FocusedElement is not System.Windows.Controls.Primitives.ButtonBase:
            case Key.MediaPlayPause:
                e.Handled = true;
                await RunMediaActionAsync(_media.TogglePlayPauseAsync, "keyboard play/pause");
                break;
            case Key.MediaNextTrack:
                e.Handled = true;
                await RunMediaActionAsync(_media.NextAsync, "keyboard next track");
                break;
            case Key.MediaPreviousTrack:
                e.Handled = true;
                await RunMediaActionAsync(_media.PreviousAsync, "keyboard previous track");
                break;
        }
    }

    private async void SeekSlider_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (SeekSlider.Maximum > 0)
            await RunMediaActionAsync(
                () => _media.SeekAsync(TimeSpan.FromSeconds(SeekSlider.Value)), "timeline seek");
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
                    FontSize = 13,
                    Margin = new Thickness(5, 5, 5, 5),
                    MinHeight = string.IsNullOrWhiteSpace(line) ? 8 : 0,
                    TextWrapping = TextWrapping.Wrap
                };
                item.SetResourceReference(TextBlock.ForegroundProperty, "SecondaryTextBrush");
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
            previous.SetResourceReference(TextBlock.ForegroundProperty, "SecondaryTextBrush");
            previous.FontWeight = FontWeights.Normal;
        }
        if (LyricsList.Items[index] is TextBlock current)
        {
            current.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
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
        WaterProgress.Value = progress;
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
                    Foreground = (System.Windows.Media.Brush)FindResource("MutedTextBrush"),
                    FontSize = 10,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(8, 0, 0, 0)
                };
                dueText.SetResourceReference(TextBlock.ForegroundProperty, "MutedTextBrush");
                DockPanel.SetDock(dueText, Dock.Right);
                row.Children.Add(dueText);
            }

            var card = new Border
            {
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(8, 3, 5, 3),
                Child = row
            };
            card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
            TaskItems.Children.Add(card);
        }

        if (tasks.Length == 0)
        {
            var message = _state.Tasks.Count == 0
                ? "Chưa có công việc. Thêm một việc nhỏ để bắt đầu."
                : "Không có công việc trong bộ lọc này.";
            var empty = new TextBlock
            {
                Text = message,
                Margin = new Thickness(3, 12, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            empty.SetResourceReference(TextBlock.ForegroundProperty, "MutedTextBrush");
            TaskItems.Children.Add(empty);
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
        var dialog = new OpenFileDialog { Multiselect = true, Title = "Chọn file để ghim vào File Shelf" };
        if (dialog.ShowDialog() == true) AddShelfFiles(dialog.FileNames);
    }

    private void Window_DragEnter(object sender, WpfDragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            return;

        _isFileDragOver = true;
        _collapseTimer.Stop();
        if (!_expanded)
            SetExpanded(true);
        if (_currentPage != "Shelf")
            SelectPage("Shelf");
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
    }

    private void Window_DragLeave(object sender, WpfDragEventArgs e)
    {
        _isFileDragOver = false;
        if (!IsMouseOver && !_state.PinOpen)
        {
            _collapseTimer.Stop();
            _collapseTimer.Start();
        }
    }

    private void Window_DragOver(object sender, WpfDragEventArgs e)
    {
        var hasFiles = e.Data.GetDataPresent(DataFormats.FileDrop);
        _isFileDragOver = hasFiles;
        if (hasFiles)
        {
            _collapseTimer.Stop();
            e.Effects = DragDropEffects.Copy;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void Window_Drop(object sender, WpfDragEventArgs e)
    {
        _isFileDragOver = false;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
            AddShelfFiles(files);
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
        if (dialog.ShowDialog() == WinForms.DialogResult.OK)
            AddShelfFiles([dialog.SelectedPath]);
    }

    private void UpdateShelfItems()
    {
        ShelfItems.Children.Clear();
        foreach (var path in _state.ShelfFiles.ToArray())
        {
            var row = new DockPanel { LastChildFill = true };
            var remove = new Button { Content = "×", Width = 30, Tag = path, Padding = new Thickness(4), ToolTip = "Bỏ khỏi shelf" };
            remove.Click += RemoveShelf_Click;
            DockPanel.SetDock(remove, Dock.Right); row.Children.Add(remove);
            var open = new Button { Content = "Mở", Tag = path, Margin = new Thickness(3), Padding = new Thickness(8, 5, 8, 5) };
            open.Click += OpenShelf_Click;
            DockPanel.SetDock(open, Dock.Right); row.Children.Add(open);
            var trimmedPath = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var displayName = Path.GetFileName(trimmedPath);
            if (string.IsNullOrWhiteSpace(displayName)) displayName = path;
            var label = new TextBlock { Text = displayName, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = path, Margin = new Thickness(7, 0, 5, 0) };
            label.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryTextBrush");
            row.Children.Add(label);
            var card = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(4), Margin = new Thickness(0, 3, 0, 3), Child = row, Tag = path };
            card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
            card.PreviewMouseLeftButtonDown += ShelfCard_MouseDown;
            card.PreviewMouseMove += ShelfCard_MouseMove;
            ShelfItems.Children.Add(card);
        }
        if (_state.ShelfFiles.Count == 0)
        {
            var empty = new TextBlock { Text = "Thả file vào cửa sổ này hoặc chọn file để ghim.", Margin = new Thickness(3, 12, 0, 0), TextWrapping = TextWrapping.Wrap };
            empty.SetResourceReference(TextBlock.ForegroundProperty, "MutedTextBrush");
            ShelfItems.Children.Add(empty);
        }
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
            var answer = MessageBox.Show(
                $"Bạn sắp mở một tệp có thể thực thi:\n\n{path}\n\nChỉ tiếp tục nếu bạn tin tưởng tệp này.",
                "Xác nhận mở tệp", MessageBoxButton.YesNo, MessageBoxImage.Warning);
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
                Notify("Không tìm thấy mục File Shelf", "Đường dẫn có thể đã bị di chuyển hoặc xóa.");
        }
        catch (Exception ex)
        {
            CrashLogger.Write("FileShelf", ex, $"Could not open shelf item: {Path.GetFileName(path)}");
            Notify("Không mở được mục File Shelf", ex.Message);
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
        try { KeyboardValue.Text = WinInterop.GetForegroundKeyboardLanguage(); }
        catch (Exception ex) { CrashLogger.Write("SystemInfo", ex, "Could not query foreground keyboard language."); KeyboardValue.Text = "Không khả dụng"; }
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
            _updatingStartupCheck = true;
            StartupCheck.IsChecked = enabled;
            _updatingStartupCheck = false;
            SaveState();
        }
        catch (Exception ex)
        {
            _updatingStartupCheck = true;
            StartupCheck.IsChecked = _state.StartWithWindows;
            _updatingStartupCheck = false;
            CrashLogger.Write("Startup", ex);
            Notify("Không đổi được tùy chọn khởi động", ex.Message);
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
            StopTransientAnimations();
            Hide();
            UpdatePageTimers();
        }
        else if (!fullscreen && _hiddenByFullscreen && !_hiddenByUser && !IsVisible)
        {
            _hiddenByFullscreen = false;
            Show();
            Topmost = true;
            UpdatePageTimers();
        }
    }

    private void ApplyThemeFromState()
    {
        if (ThemeManager.TryApply(_state, out var warning))
        {
            if (!string.IsNullOrWhiteSpace(warning))
                ShowStartupWarningOnce(warning);
            return;
        }

        if (!string.IsNullOrWhiteSpace(warning))
            ShowStartupWarningOnce(warning);
    }

    private void Theme_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _loadingState)
            return;

        var selected = ThemeCombo.SelectedValue?.ToString();
        if (!ThemeCatalog.IsKnown(selected))
            return;

        var previousTheme = _state.ThemeName;
        _state.ThemeName = selected!;
        if (!ThemeManager.TryApply(_state, out var warning))
        {
            _state.ThemeName = previousTheme;
            ThemeCombo.SelectedValue = previousTheme;
            if (!string.IsNullOrWhiteSpace(warning))
                Notify("Không đổi được giao diện", warning);
            return;
        }

        if (!string.IsNullOrWhiteSpace(warning))
            Notify("Giao diện Windows", warning);
        SaveState();
    }

    private void SurfaceOpacity_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (SurfaceOpacityValue is not null)
            SurfaceOpacityValue.Text = $"{(int)Math.Round(e.NewValue)}%";
    }

    private void AccentPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button ||
            !ThemeColorUtility.TryParseHex(button.Tag?.ToString(), out var preset))
            return;

        AccentHexInput.Text = preset.ToHex();
        ApplyAppearance_Click(sender, e);
    }

    private void ApplyAppearance_Click(object sender, RoutedEventArgs e)
    {
        var requestedAccent = AccentHexInput.Text.Trim();
        if (!string.IsNullOrEmpty(requestedAccent))
        {
            if (!ThemeColorUtility.TryParseHex(requestedAccent, out var parsed))
            {
                MessageBox.Show("Mã màu phải có dạng #RRGGBB, ví dụ #8B7CFF.", "Màu nhấn không hợp lệ",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                AccentHexInput.Focus();
                return;
            }

            requestedAccent = parsed.ToHex();
        }

        var previousAccent = _state.AccentColorOverride;
        var previousOpacity = _state.SurfaceOpacityPercent;
        _state.AccentColorOverride = requestedAccent;
        _state.SurfaceOpacityPercent = (int)Math.Round(SurfaceOpacitySlider.Value);
        if (!ThemeManager.TryApply(_state, out var warning))
        {
            _state.AccentColorOverride = previousAccent;
            _state.SurfaceOpacityPercent = previousOpacity;
            AccentHexInput.Text = previousAccent;
            SurfaceOpacitySlider.Value = previousOpacity;
            Notify("Không áp dụng được tùy chỉnh", warning ?? "Giao diện hiện tại được giữ nguyên.");
            return;
        }

        AccentHexInput.Text = _state.AccentColorOverride;
        SaveState();
        Notify("Đã cập nhật giao diện", "Màu nhấn và độ trong suốt đã được lưu.");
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

        // Keep the shell bound to the semantic theme token so live theme and opacity
        // changes apply immediately while DWM remains a backdrop-only enhancement.
        Shell.SetResourceReference(Border.BackgroundProperty, "PanelBrush");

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
