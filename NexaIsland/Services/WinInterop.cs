using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using NexaIsland.Core.Shell;

namespace NexaIsland.Services;

public static class WinInterop
{
    private const uint MonitorDefaultToNearest = 2;
    private const uint DpiTypeEffective = 0;

    [StructLayout(LayoutKind.Sequential)]
    public struct SystemPowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetSystemPowerStatus(out SystemPowerStatus status);

    [DllImport("user32.dll")]
    public static extern short GetKeyState(int virtualKey);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    public static extern IntPtr GetKeyboardLayout(uint threadId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxCount);

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHQueryUserNotificationState(out uint notificationState);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(ref RECT rect, uint flags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr hmonitor, uint dpiType, out uint dpiX, out uint dpiY);

    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr hwnd, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

    /// <summary>
    /// Re-centers an already-sized HWND without changing its animated dimensions.
    /// </summary>
    public static bool TryCenterWindowOnMonitor(
        IntPtr hwnd,
        System.Drawing.Rectangle workArea,
        double widthDip,
        double heightDip,
        double scaleX,
        double scaleY)
    {
        if (hwnd == IntPtr.Zero || workArea.Width <= 0 || workArea.Height <= 0 ||
            !double.IsFinite(widthDip) || !double.IsFinite(heightDip) ||
            !double.IsFinite(scaleX) || !double.IsFinite(scaleY) ||
            widthDip <= 0 || heightDip <= 0 || scaleX <= 0 || scaleY <= 0)
            return false;

        var width = Math.Clamp((int)Math.Round(widthDip * scaleX), 1, workArea.Width);
        var height = Math.Clamp((int)Math.Round(heightDip * scaleY), 1, workArea.Height);
        var x = Math.Clamp(
            workArea.Left + (workArea.Width - width) / 2,
            workArea.Left, workArea.Right - width);
        var y = Math.Clamp(
            workArea.Top + Math.Min((int)Math.Round(8 * scaleY), Math.Max(0, workArea.Height - height)),
            workArea.Top, workArea.Bottom - height);

        if (SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0,
            SwpNoSize | SwpNoZOrder | SwpNoActivate))
            return true;

        CrashLogger.Write("WindowPosition",
            new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()),
            "Could not re-center the island during its size transition.");
        return false;
    }

    /// <summary>
    /// Positions a WPF window using physical screen coordinates. Screen origins are
    /// already virtual-desktop coordinates and must not be divided by the monitor DPI.
    /// </summary>
    public static bool TryPositionWindowOnMonitor(
        IntPtr hwnd,
        System.Drawing.Rectangle workArea,
        double widthDip,
        double heightDip,
        double scaleX,
        double scaleY)
    {
        if (hwnd == IntPtr.Zero || workArea.Width <= 0 || workArea.Height <= 0 ||
            !double.IsFinite(widthDip) || !double.IsFinite(heightDip) ||
            !double.IsFinite(scaleX) || !double.IsFinite(scaleY) ||
            widthDip <= 0 || heightDip <= 0 || scaleX <= 0 || scaleY <= 0)
            return false;

        var width = Math.Clamp((int)Math.Round(widthDip * scaleX), 1, workArea.Width);
        var height = Math.Clamp((int)Math.Round(heightDip * scaleY), 1, workArea.Height);
        var x = workArea.Left + Math.Max(0, (workArea.Width - width) / 2);
        var y = workArea.Top + Math.Min((int)Math.Round(8 * scaleY), Math.Max(0, workArea.Height - height));
        x = Math.Clamp(x, workArea.Left, workArea.Right - width);
        y = Math.Clamp(y, workArea.Top, workArea.Bottom - height);

        if (SetWindowPos(hwnd, IntPtr.Zero, x, y, width, height, SwpNoZOrder | SwpNoActivate))
            return true;

        CrashLogger.Write("WindowPosition",
            new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()),
            "Could not position the island on the selected monitor.");
        return false;
    }

    public static bool IsCapsLockOn() => (GetKeyState(0x14) & 1) == 1;

    public static string GetForegroundKeyboardLanguage()
    {
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return "Không khả dụng";
            var thread = GetWindowThreadProcessId(hwnd, out _);
            var layout = GetKeyboardLayout(thread).ToInt64();
            var languageId = (int)(layout & 0xFFFF);
            return System.Globalization.CultureInfo.GetCultureInfo(languageId).DisplayName;
        }
        catch (Exception ex)
        {
            CrashLogger.Write("WinInterop", ex, "Could not read foreground keyboard language.");
            return "Không khả dụng";
        }
    }

    /// <summary>Returns a best-effort DPI scale for the monitor containing this window.</summary>
    public static (double X, double Y) GetDpiScale(IntPtr hwnd)
    {
        try
        {
            if (hwnd != IntPtr.Zero)
            {
                var dpi = GetDpiForWindow(hwnd);
                if (dpi > 0) return (dpi / 96d, dpi / 96d);

                var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
                if (monitor != IntPtr.Zero && GetDpiForMonitor(monitor, DpiTypeEffective, out var dpiX, out var dpiY) == 0)
                    return (Math.Max(1, dpiX) / 96d, Math.Max(1, dpiY) / 96d);
            }
        }
        catch (DllNotFoundException)
        {
            // Older Windows installations may not expose the optional DPI helper DLL.
            return (1d, 1d);
        }
        catch (EntryPointNotFoundException)
        {
            // Older Windows builds may not expose GetDpiForWindow; use the 96-DPI fallback.
            return (1d, 1d);
        }
        catch (Exception ex) { CrashLogger.Write("WinInterop", ex, "Could not query monitor DPI; using 96 DPI."); }
        return (1d, 1d);
    }

    /// <summary>Returns effective DPI for the monitor containing the given physical bounds.</summary>
    public static (double X, double Y) GetDpiScaleForBounds(System.Drawing.Rectangle bounds)
    {
        try
        {
            var rect = new RECT
            {
                Left = bounds.Left,
                Top = bounds.Top,
                Right = bounds.Right,
                Bottom = bounds.Bottom
            };
            var monitor = MonitorFromRect(ref rect, MonitorDefaultToNearest);
            if (monitor != IntPtr.Zero &&
                GetDpiForMonitor(monitor, DpiTypeEffective, out var dpiX, out var dpiY) == 0)
                return (Math.Max(1, dpiX) / 96d, Math.Max(1, dpiY) / 96d);
        }
        catch (DllNotFoundException)
        {
            return (1d, 1d);
        }
        catch (EntryPointNotFoundException)
        {
            return (1d, 1d);
        }
        catch (Exception ex)
        {
            CrashLogger.Write("WinInterop", ex, "Could not query target-monitor DPI; using 96 DPI.");
        }

        return (1d, 1d);
    }

    public static bool IsForegroundFullscreen()
    {
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var rect)) return false;

            GetWindowThreadProcessId(hwnd, out var processId);

            var className = new StringBuilder(256);
            _ = GetClassName(hwnd, className, className.Capacity);
            var name = className.ToString();

            var queryResult = SHQueryUserNotificationState(out var notificationState);
            if (queryResult != 0) notificationState = 0;

            var screen = Screen.FromHandle(hwnd).Bounds;
            const int tolerance = 2;
            var coversMonitor = rect.Left <= screen.Left + tolerance && rect.Top <= screen.Top + tolerance &&
                                rect.Right >= screen.Right - tolerance && rect.Bottom >= screen.Bottom - tolerance;
            return FullscreenPolicy.ShouldHide(notificationState, coversMonitor, name, processId == Environment.ProcessId);
        }
        catch (Exception ex)
        {
            CrashLogger.Write("WinInterop", ex, "Fullscreen detection failed; keeping the island visible.");
            return false;
        }
    }
}
