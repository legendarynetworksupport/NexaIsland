using System.Text.Json;
using NexaIsland.Core.Theming;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class ThemePreferencesTests
{
    [Fact]
    public void OldSettingsWithoutAppearanceFieldsMigrateToDefaults()
    {
        var legacy = JsonSerializer.Deserialize<ThemePreferences>("{}");
        var normalized = ThemePreferences.Normalize(legacy);

        Assert.Equal("Midnight", normalized.ThemeName);
        Assert.Equal(string.Empty, normalized.AccentColorOverride);
        Assert.Equal(88, normalized.SurfaceOpacityPercent);
    }

    [Fact]
    public void NormalizesInvalidThemeAccentAndOpacity()
    {
        var normalized = ThemePreferences.Normalize(new ThemePreferences
        {
            ThemeName = "not-a-theme",
            AccentColorOverride = "#GG0000",
            SurfaceOpacityPercent = 140
        });

        Assert.Equal("Midnight", normalized.ThemeName);
        Assert.Equal(string.Empty, normalized.AccentColorOverride);
        Assert.Equal(100, normalized.SurfaceOpacityPercent);
    }

    [Fact]
    public void RoundTripsCustomAppearanceSettings()
    {
        var preferences = new ThemePreferences
        {
            ThemeName = "Aurora",
            AccentColorOverride = "#42E6D2",
            SurfaceOpacityPercent = 73
        };

        var json = JsonSerializer.Serialize(preferences);
        var restored = ThemePreferences.Normalize(JsonSerializer.Deserialize<ThemePreferences>(json));

        Assert.Equal(preferences.ThemeName, restored.ThemeName);
        Assert.Equal(preferences.AccentColorOverride, restored.AccentColorOverride);
        Assert.Equal(preferences.SurfaceOpacityPercent, restored.SurfaceOpacityPercent);
    }

    [Fact]
    public void ClampsOpacityAtTheLowerBound()
    {
        var normalized = ThemePreferences.Normalize(new ThemePreferences { SurfaceOpacityPercent = 1 });
        Assert.Equal(60, normalized.SurfaceOpacityPercent);
    }
}
