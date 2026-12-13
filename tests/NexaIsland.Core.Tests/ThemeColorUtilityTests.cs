using NexaIsland.Core.Theming;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class ThemeColorUtilityTests
{
    [Theory]
    [InlineData("#AABBCC", 170, 187, 204)]
    [InlineData("00FF80", 0, 255, 128)]
    [InlineData("#000000", 0, 0, 0)]
    public void ParsesSixDigitHexColors(string input, byte red, byte green, byte blue)
    {
        Assert.True(ThemeColorUtility.TryParseHex(input, out var color));
        Assert.Equal(new RgbColor(red, green, blue), color);
    }

    [Theory]
    [InlineData("")]
    [InlineData("#FFF")]
    [InlineData("#GG0000")]
    [InlineData("#FF000000")]
    [InlineData("FF00")]
    public void RejectsInvalidHexColors(string input) =>
        Assert.False(ThemeColorUtility.TryParseHex(input, out _));

    [Fact]
    public void CalculatesBlackAndWhiteContrast()
    {
        var ratio = ThemeColorUtility.GetContrastRatio(
            new RgbColor(255, 255, 255),
            new RgbColor(0, 0, 0));

        Assert.Equal(21d, ratio, 5);
    }

    [Fact]
    public void ChoosesReadableTextForLightAndDarkAccents()
    {
        Assert.Equal(new RgbColor(8, 8, 10),
            ThemeColorUtility.GetBestContrastingText(new RgbColor(255, 255, 255)));
        Assert.Equal(new RgbColor(255, 255, 255),
            ThemeColorUtility.GetBestContrastingText(new RgbColor(20, 40, 90)));
    }

    [Fact]
    public void AllThemeBodyTextSamplesMeetWcagAa()
    {
        Assert.All(ThemeCatalog.GetContrastSamples(),
            sample => Assert.True(sample.ContrastRatio >= 4.5, $"{sample.Name} contrast was {sample.ContrastRatio:F2}:1."));
    }

    [Theory]
    [InlineData("Midnight", "Midnight")]
    [InlineData("Aurora", "Aurora")]
    [InlineData("Sunset", "Sunset")]
    [InlineData("Mono", "Mono")]
    [InlineData("Light", "Light")]
    [InlineData("WindowsAccent", "WindowsAccent")]
    [InlineData("Unknown", "Midnight")]
    [InlineData(null, "Midnight")]
    public void NormalizesThemeNames(string? input, string expected) =>
        Assert.Equal(expected, ThemeCatalog.Normalize(input));
}
