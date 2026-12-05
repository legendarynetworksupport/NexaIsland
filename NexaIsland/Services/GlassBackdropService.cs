using System.Runtime.InteropServices;

namespace NexaIsland.Services;

/// <summary>
/// Applies the Windows 11 system backdrop where supported. WPF's layered-window
/// fallback remains responsible for rendering a readable translucent surface.
/// </summary>
public static class GlassBackdropService
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaSystemBackdropType = 38;

    private const int DwmSystemBackdropNone = 1;
    private const int DwmSystemBackdropMainWindow = 2;
    private const int DwmSystemBackdropTransientWindow = 3;
    private const int DwmWindowCornerRound = 2;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);

    /// <summary>
    /// Applies "Acrylic", "Mica", or "None". Returns true when Windows accepted
    /// the system-backdrop request. Older Windows builds use the WPF translucent fallback.
    /// </summary>
    public static bool TryApply(IntPtr hwnd, string? style)
    {
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621))
            return false;

        var backdrop = style switch
        {
            "Acrylic" => DwmSystemBackdropTransientWindow,
            "Mica" => DwmSystemBackdropMainWindow,
            _ => DwmSystemBackdropNone
        };

        try
        {
            var result = DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref backdrop, sizeof(int));
            if (result != 0)
            {
                CrashLogger.Write("WinGlass", new InvalidOperationException($"DwmSetWindowAttribute returned HRESULT 0x{result:X8}."),
                    "The native backdrop is unavailable; using the WPF translucent fallback.");
                return false;
            }

            // These are enhancements only; failure must not disable the backdrop.
            var darkMode = 1;
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref darkMode, sizeof(int));
            var roundedCorners = DwmWindowCornerRound;
            _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref roundedCorners, sizeof(int));
            return true;
        }
        catch (DllNotFoundException ex)
        {
            CrashLogger.Write("WinGlass", ex, "DWM is unavailable; using the WPF translucent fallback.");
            return false;
        }
        catch (EntryPointNotFoundException ex)
        {
            CrashLogger.Write("WinGlass", ex, "This Windows build does not expose the requested DWM API.");
            return false;
        }
        catch (Exception ex)
        {
            CrashLogger.Write("WinGlass", ex, "Backdrop setup failed; using the WPF translucent fallback.");
            return false;
        }
    }
}
