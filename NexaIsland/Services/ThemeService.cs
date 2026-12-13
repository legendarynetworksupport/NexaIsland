using Microsoft.Win32;
using NexaIsland.Core.Themes;
using System.Windows;
using System.Windows.Media;

namespace NexaIsland.Services;

internal static class ThemeService
{
    private static readonly string[] SurfaceBrushKeys =
    [
        "PanelBrush", "SurfaceBrush", "SurfaceRaisedBrush", "SurfaceHoverBrush",
        "SurfacePressedBrush", "SurfaceSubtleBrush", "SurfaceInsetBrush",
        "InputBrush", "CardBrush", "NavigationSelectedBrush", "NavigationSelectedGradientBrush"
    ];

    public static void Apply(System.Windows.Application application, string? themeName, string? accentHex, int surfaceOpacityPercent)
    {
        ArgumentNullException.ThrowIfNull(application);
        var selected = themeName is "Aurora" or "Sunset" or "Mono" or "Light" or "WindowsAccent"
            ? themeName
            : "Midnight";
        var dictionaryName = selected == "WindowsAccent"
            ? (ReadWindowsLightMode() ? "Light" : "Midnight")
            : selected;
        var theme = new ResourceDictionary
        {
            Source = new Uri($"/NexaIsland;component/Themes/Theme.{dictionaryName}.xaml", UriKind.Relative)
        };

        RgbColor? accent = null;
        if (selected == "WindowsAccent" && TryReadWindowsAccent(out var windowsAccent))
            accent = windowsAccent;
        if (ThemeColorUtility.TryParseHex(accentHex, out var customAccent))
            accent = customAccent;
        if (accent is RgbColor custom)
            ApplyAccent(theme, custom);

        SetSurfaceOpacity(theme, surfaceOpacityPercent);

        var dictionaries = application.Resources.MergedDictionaries;
        foreach (var previous in dictionaries.Where(item =>
                     item.Source?.OriginalString.Contains("Themes/Theme.", StringComparison.OrdinalIgnoreCase) == true).ToArray())
            dictionaries.Remove(previous);
        dictionaries.Add(theme);
    }

    public static void ApplySurfaceOpacity(System.Windows.Application application, int surfaceOpacityPercent)
    {
        ArgumentNullException.ThrowIfNull(application);
        var activeTheme = application.Resources.MergedDictionaries.LastOrDefault(item =>
            item.Source?.OriginalString.Contains("Themes/Theme.", StringComparison.OrdinalIgnoreCase) == true);
        if (activeTheme is not null)
            SetSurfaceOpacity(activeTheme, surfaceOpacityPercent);
    }

    private static void SetSurfaceOpacity(ResourceDictionary theme, int surfaceOpacityPercent)
    {
        var opacity = Math.Clamp(surfaceOpacityPercent, 60, 100) / 100d;
        foreach (var key in SurfaceBrushKeys)
        {
            if (theme[key] is System.Windows.Media.Brush brush)
            {
                var clone = (System.Windows.Media.Brush)brush.CloneCurrentValue();
                clone.Opacity = opacity;
                theme[key] = clone;
            }
        }
    }

    private static void ApplyAccent(ResourceDictionary theme, RgbColor accent)
    {
        var companion = ThemeColorUtility.GetGradientCompanion(accent);
        var color = System.Windows.Media.Color.FromRgb(accent.R, accent.G, accent.B);
        var hover = System.Windows.Media.Color.FromRgb(companion.R, companion.G, companion.B);
        var text = ThemeColorUtility.GetContrastingText(accent);
        var textColor = System.Windows.Media.Color.FromRgb(text.R, text.G, text.B);
        theme["AccentBrush"] = new SolidColorBrush(color);
        theme["AccentHoverBrush"] = new SolidColorBrush(hover);
        theme["AccentGradientBrush"] = new LinearGradientBrush(color, hover, new System.Windows.Point(0, 0), new System.Windows.Point(1, 1));
        theme["AccentHoverGradientBrush"] = new LinearGradientBrush(hover, color, new System.Windows.Point(0, 0), new System.Windows.Point(1, 1));
        theme["NavigationSelectedGradientBrush"] = new LinearGradientBrush(
            System.Windows.Media.Color.FromArgb(0x44, accent.R, accent.G, accent.B),
            System.Windows.Media.Color.FromArgb(0x1F, companion.R, companion.G, companion.B),
            new System.Windows.Point(0, 0), new System.Windows.Point(1, 0));
        theme["OnAccentBrush"] = new SolidColorBrush(textColor);
        theme["FocusBrush"] = new SolidColorBrush(color);
        theme["NavigationSelectedBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x3A, accent.R, accent.G, accent.B));
        theme["NavigationSelectedBorderBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xA6, accent.R, accent.G, accent.B));
        theme[System.Windows.SystemColors.HighlightBrushKey] = new SolidColorBrush(color);
        theme[System.Windows.SystemColors.HighlightTextBrushKey] = new SolidColorBrush(textColor);
    }

    private static bool ReadWindowsLightMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int light && light == 1;
        }
        catch { return false; }
    }

    private static bool TryReadWindowsAccent(out RgbColor accent)
    {
        accent = default;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            if (key?.GetValue("ColorizationColor") is not int raw) return false;
            var value = unchecked((uint)raw);
            accent = new RgbColor(
                (byte)((value >> 16) & 0xFF),
                (byte)((value >> 8) & 0xFF),
                (byte)(value & 0xFF));
            return true;
        }
        catch { return false; }
    }
}
