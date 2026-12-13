using System.Text.Json;
using NexaIsland.Core.Themes;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class ThemePreferencesTests
{
    [Fact]
    public void LegacySettingsWithoutThemeFieldsUseSafeDefaults()
    {
        const string legacyJson = """{"SchemaVersion":2,"LastPage":"Music","StartWithWindows":false}""";

        var preferences = JsonSerializer.Deserialize<ThemePreferences>(legacyJson)!.Normalize();

        Assert.Equal("Midnight", preferences.ThemeName);
        Assert.Equal(string.Empty, preferences.AccentHex);
        Assert.Equal(88, preferences.SurfaceOpacityPercent);
    }

    [Fact]
    public void CurrentThemePreferencesRoundTripWithoutChangingTopLevelPropertyNames()
    {
        var expected = new ThemePreferences
        {
            ThemeName = "Aurora",
            AccentHex = "#0891B2",
            SurfaceOpacityPercent = 72
        };

        var json = JsonSerializer.Serialize(expected);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal("Aurora", root.GetProperty("ThemeName").GetString());
        Assert.Equal("#0891B2", root.GetProperty("AccentHex").GetString());
        Assert.Equal(72, root.GetProperty("SurfaceOpacityPercent").GetInt32());
        Assert.False(root.TryGetProperty("ThemePreferences", out _));

        var actual = JsonSerializer.Deserialize<ThemePreferences>(json)!.Normalize();
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("NotATheme", "#GG1122", 10, "Midnight", "", 60)]
    [InlineData("Sunset", "#e11d48", 150, "Sunset", "#E11D48", 100)]
    [InlineData("WindowsAccent", " #0891b2 ", 0, "WindowsAccent", "#0891B2", 60)]
    public void NormalizeValidatesThemeHexAndOpacity(
        string themeName,
        string accentHex,
        int opacity,
        string expectedTheme,
        string expectedAccent,
        int expectedOpacity)
    {
        var normalized = new ThemePreferences
        {
            ThemeName = themeName,
            AccentHex = accentHex,
            SurfaceOpacityPercent = opacity
        }.Normalize();

        Assert.Equal(expectedTheme, normalized.ThemeName);
        Assert.Equal(expectedAccent, normalized.AccentHex);
        Assert.Equal(expectedOpacity, normalized.SurfaceOpacityPercent);
    }

    [Fact]
    public void MissingAccentAndOpacityFieldsUseDefaults()
    {
        const string json = """{"ThemeName":"Light"}""";

        var preferences = JsonSerializer.Deserialize<ThemePreferences>(json)!.Normalize();

        Assert.Equal("Light", preferences.ThemeName);
        Assert.Equal(string.Empty, preferences.AccentHex);
        Assert.Equal(88, preferences.SurfaceOpacityPercent);
    }
}
