namespace NexaIsland.Core.Themes;

/// <summary>
/// Pure theme preference contract for the existing settings JSON fields.
/// Property names intentionally match IslandState's top-level properties to keep
/// current and pre-theme settings files backward-compatible.
/// </summary>
public sealed record ThemePreferences
{
    public string ThemeName { get; init; } = "Midnight";
    public string AccentHex { get; init; } = string.Empty;
    public int SurfaceOpacityPercent { get; init; } = 88;

    public ThemePreferences Normalize()
    {
        var theme = ThemeName is "Midnight" or "Aurora" or "Sunset" or "Mono" or "Light" or "WindowsAccent"
            ? ThemeName
            : "Midnight";
        var accent = ThemeColorUtility.TryParseHex(AccentHex, out var parsedAccent)
            ? parsedAccent.ToHex()
            : string.Empty;

        return this with
        {
            ThemeName = theme,
            AccentHex = accent,
            SurfaceOpacityPercent = Math.Clamp(SurfaceOpacityPercent, 60, 100)
        };
    }
}
