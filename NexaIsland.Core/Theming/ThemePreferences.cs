namespace NexaIsland.Core.Theming;

/// <summary>
/// Pure appearance preferences with defaults and normalization for additive JSON migrations.
/// The desktop app may keep these values as root-level settings for backwards compatibility.
/// </summary>
public sealed class ThemePreferences
{
    public string ThemeName { get; set; } = "Midnight";
    public string AccentColorOverride { get; set; } = string.Empty;
    public int SurfaceOpacityPercent { get; set; } = 88;

    public static ThemePreferences Normalize(ThemePreferences? source)
    {
        source ??= new ThemePreferences();
        return new ThemePreferences
        {
            ThemeName = ThemeCatalog.Normalize(source.ThemeName),
            AccentColorOverride = ThemeColorUtility.TryParseHex(source.AccentColorOverride, out var accent)
                ? accent.ToHex()
                : string.Empty,
            SurfaceOpacityPercent = Math.Clamp(source.SurfaceOpacityPercent, 60, 100)
        };
    }
}
