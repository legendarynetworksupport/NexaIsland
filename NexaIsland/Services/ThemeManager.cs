using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using NexaIsland.Core.Theming;
using NexaIsland.Models;

namespace NexaIsland.Services;

internal static class ThemeManager
{
    private const string ThemeDictionaryMarker = "__NexaIslandActiveTheme";

    private static readonly string[] OpacityBrushKeys =
    [
        "PanelBrush", "SurfaceBrush", "SurfaceRaisedBrush", "SurfaceHoverBrush",
        "SurfacePressedBrush", "SurfaceSubtleBrush", "SurfaceInsetBrush",
        "SurfaceBorderBrush", "InputBrush", "CardBrush",
        "NavigationSelectedBrush", "NavigationSelectedBorderBrush"
    ];

    public static bool TryApply(IslandState state, out string? warning)
    {
        warning = null;
        try
        {
            var highContrast = SystemParameters.HighContrast;
            var selectedTheme = ThemeCatalog.Normalize(state.ThemeName);
            var dictionaryTheme = selectedTheme;
            string? windowsAccent = null;

            if (!highContrast && selectedTheme == "WindowsAccent")
            {
                if (TryReadWindowsAccent(out var accent, out var useLightTheme))
                {
                    windowsAccent = accent;
                    dictionaryTheme = useLightTheme ? "Light" : "WindowsAccent";
                }
                else
                {
                    dictionaryTheme = "Midnight";
                    warning = "Không đọc được màu nhấn Windows; đã dùng giao diện Midnight.";
                }
            }

            var dictionary = highContrast
                ? CreateHighContrastDictionary()
                : new ResourceDictionary
                {
                    Source = new Uri($"/NexaIsland;component/Themes/Theme.{dictionaryTheme}.xaml", UriKind.Relative)
                };

            // Windows High Contrast has priority over custom themes, accent overrides and
            // opacity. The user's choices remain saved and are restored when HC is disabled.
            if (!highContrast)
            {
                var requestedAccent = string.IsNullOrWhiteSpace(state.AccentColorOverride)
                    ? windowsAccent
                    : state.AccentColorOverride;
                if (ThemeColorUtility.TryParseHex(requestedAccent, out var accentColor))
                {
                    SetBrush(dictionary, "AccentBrush", accentColor);
                    SetBrush(dictionary, "AccentHoverBrush", ThemeColorUtility.Lighten(accentColor));
                    SetBrush(dictionary, "OnAccentBrush", ThemeColorUtility.GetBestContrastingText(accentColor));
                    SetBrush(dictionary, "FocusBrush", accentColor);
                }
                else if (!string.IsNullOrWhiteSpace(state.AccentColorOverride))
                {
                    state.AccentColorOverride = string.Empty;
                    warning = "Mã màu nhấn không hợp lệ; đã khôi phục màu mặc định của giao diện.";
                }

                if (dictionary["AccentBrush"] is SolidColorBrush accentForGradient &&
                    dictionary["AccentHoverBrush"] is SolidColorBrush hoverForGradient)
                {
                    var primaryGradient = new LinearGradientBrush(
                        accentForGradient.Color, hoverForGradient.Color,
                        new System.Windows.Point(0, 0), new System.Windows.Point(1, 0));
                    primaryGradient.Freeze();
                    dictionary["AccentGradientBrush"] = primaryGradient;
                    dictionary["PrimaryActionBrush"] = primaryGradient;

                    var accent = accentForGradient.Color;
                    var hover = hoverForGradient.Color;
                    var navigationGradient = new LinearGradientBrush(
                        System.Windows.Media.Color.FromArgb(0x36, accent.R, accent.G, accent.B),
                        System.Windows.Media.Color.FromArgb(0x20, hover.R, hover.G, hover.B),
                        new System.Windows.Point(0, 0), new System.Windows.Point(1, 0));
                    navigationGradient.Freeze();
                    dictionary["NavigationSelectedBrush"] = navigationGradient;
                }

                var opacity = Math.Clamp(state.SurfaceOpacityPercent, 60, 100);
                state.SurfaceOpacityPercent = opacity;
                foreach (var key in OpacityBrushKeys)
                {
                    if (dictionary[key] is not SolidColorBrush brush)
                        continue;

                    var color = brush.Color;
                    var alpha = (byte)Math.Clamp(Math.Round(color.A * opacity / 100d), 0, 255);
                    dictionary[key] = new SolidColorBrush(
                        System.Windows.Media.Color.FromArgb(alpha, color.R, color.G, color.B));
                }
            }

            var merged = System.Windows.Application.Current.Resources.MergedDictionaries;
            for (var index = merged.Count - 1; index >= 0; index--)
            {
                var source = merged[index].Source?.OriginalString ?? string.Empty;
                if (merged[index].Contains(ThemeDictionaryMarker) ||
                    source.Contains("/Themes/Theme.", StringComparison.OrdinalIgnoreCase))
                    merged.RemoveAt(index);
            }

            dictionary[ThemeDictionaryMarker] = true;
            merged.Add(dictionary);

            // Restore native selection resources in High Contrast; otherwise use the active Nexa accent.
            if (highContrast)
            {
                System.Windows.Application.Current.Resources[System.Windows.SystemColors.HighlightBrushKey] =
                    System.Windows.SystemColors.HighlightBrush;
                System.Windows.Application.Current.Resources[System.Windows.SystemColors.HighlightTextBrushKey] =
                    System.Windows.SystemColors.HighlightTextBrush;
            }
            else
            {
                if (dictionary["AccentBrush"] is SolidColorBrush accentBrush)
                    System.Windows.Application.Current.Resources[System.Windows.SystemColors.HighlightBrushKey] = accentBrush;
                if (dictionary["OnAccentBrush"] is SolidColorBrush onAccentBrush)
                    System.Windows.Application.Current.Resources[System.Windows.SystemColors.HighlightTextBrushKey] = onAccentBrush;
            }

            return true;
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Theme", ex, "Could not apply the selected theme.");
            warning = "Không thể áp dụng giao diện đã chọn. Nexa giữ giao diện hiện tại.";
            return false;
        }
    }

    private static ResourceDictionary CreateHighContrastDictionary()
    {
        var window = System.Windows.SystemColors.WindowColor;
        var windowText = System.Windows.SystemColors.WindowTextColor;
        var control = System.Windows.SystemColors.ControlColor;
        var highlight = System.Windows.SystemColors.HighlightColor;
        var highlightText = System.Windows.SystemColors.HighlightTextColor;
        var disabled = System.Windows.SystemColors.GrayTextColor;

        static SolidColorBrush Brush(System.Windows.Media.Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        var dictionary = new ResourceDictionary
        {
            ["AccentBrush"] = Brush(highlightText),
            ["AccentHoverBrush"] = Brush(highlightText),
            ["OnAccentBrush"] = Brush(highlightText),
            ["SageBrush"] = Brush(windowText),
            ["FocusBrush"] = Brush(highlight),
            ["SuccessBrush"] = Brush(windowText),
            ["WarningBrush"] = Brush(windowText),
            ["DangerBrush"] = Brush(windowText),
            ["WindowBaseBrush"] = Brush(window),
            ["PanelBrush"] = Brush(window),
            ["SurfaceBrush"] = Brush(control),
            ["SurfaceRaisedBrush"] = Brush(control),
            ["SurfaceHoverBrush"] = Brush(control),
            ["SurfacePressedBrush"] = Brush(control),
            ["SurfaceSubtleBrush"] = Brush(control),
            ["SurfaceInsetBrush"] = Brush(window),
            ["SurfaceBorderBrush"] = Brush(windowText),
            ["InputBrush"] = Brush(window),
            ["CardBrush"] = Brush(control),
            ["NavigationSelectedBrush"] = Brush(highlight),
            ["NavigationSelectedBorderBrush"] = Brush(windowText),
            ["PrimaryTextBrush"] = Brush(windowText),
            ["SecondaryTextBrush"] = Brush(windowText),
            ["MutedTextBrush"] = Brush(windowText),
            ["MutedBrush"] = Brush(windowText),
            ["DisabledTextBrush"] = Brush(disabled),
            ["AccentGradientBrush"] = Brush(highlight),
            ["PrimaryActionBrush"] = Brush(highlight)
        };

        return dictionary;
    }

    private static void SetBrush(ResourceDictionary dictionary, string key, RgbColor color)
    {
        dictionary[key] = new SolidColorBrush(System.Windows.Media.Color.FromRgb(color.Red, color.Green, color.Blue));
    }

    private static bool TryReadWindowsAccent(out string accentHex, out bool useLightTheme)
    {
        accentHex = string.Empty;
        useLightTheme = false;

        try
        {
            if (SystemParameters.HighContrast)
                return false;

            using var personalize = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            useLightTheme = Convert.ToInt32(personalize?.GetValue("AppsUseLightTheme") ?? 0) == 1;

            using var dwm = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            var raw = dwm?.GetValue("AccentColor") ?? dwm?.GetValue("ColorizationColor");
            if (raw is null)
                return false;

            var value = Convert.ToUInt32(raw, System.Globalization.CultureInfo.InvariantCulture);
            var red = (byte)(value & 0xFF);
            var green = (byte)((value >> 8) & 0xFF);
            var blue = (byte)((value >> 16) & 0xFF);
            accentHex = new RgbColor(red, green, blue).ToHex();
            return true;
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Theme", ex, "Could not read the Windows accent color; using Midnight.");
            return false;
        }
    }
}
