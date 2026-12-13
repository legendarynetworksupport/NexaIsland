using NexaIsland.Core.Themes;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class ThemeColorUtilityTests
{
    [Theory]
    [InlineData("#6D28D9", 109, 40, 217)]
    [InlineData("22D3EE", 34, 211, 238)]
    [InlineData("#FFFFFF", 255, 255, 255)]
    public void ParsesSixDigitHex(string text, byte red, byte green, byte blue)
    {
        Assert.True(ThemeColorUtility.TryParseHex(text, out var color));
        Assert.Equal(new RgbColor(red, green, blue), color);
        Assert.Equal("#" + text.TrimStart('#').ToUpperInvariant(), color.ToHex());
    }

    [Theory]
    [InlineData("")]
    [InlineData("#FFF")]
    [InlineData("#GG1122")]
    [InlineData("12345")]
    [InlineData("#12345678")]
    public void RejectsInvalidHex(string text) =>
        Assert.False(ThemeColorUtility.TryParseHex(text, out _));

    [Fact]
    public void BlackAndWhiteHaveMaximumContrast() =>
        Assert.Equal(21d, ThemeColorUtility.ContrastRatio(
            new RgbColor(0, 0, 0), new RgbColor(255, 255, 255)), 6);

    [Theory]
    [InlineData(109, 40, 217)]
    [InlineData(29, 78, 216)]
    [InlineData(225, 29, 72)]
    public void AccentTextChoiceMeetsContrast(byte red, byte green, byte blue)
    {
        var accent = new RgbColor(red, green, blue);
        var foreground = ThemeColorUtility.GetContrastingText(accent);
        Assert.True(ThemeColorUtility.ContrastRatio(accent, foreground) >= 4.5);
    }

    [Theory]
    [InlineData(109, 40, 217)]
    [InlineData(8, 145, 178)]
    [InlineData(225, 29, 72)]
    [InlineData(29, 78, 216)]
    [InlineData(249, 250, 251)]
    [InlineData(119, 119, 119)]
    public void AccentGradientCompanionDoesNotReduceForegroundContrast(byte red, byte green, byte blue)
    {
        var accent = new RgbColor(red, green, blue);
        var foreground = ThemeColorUtility.GetContrastingText(accent);
        var companion = ThemeColorUtility.GetGradientCompanion(accent);

        Assert.True(ThemeColorUtility.ContrastRatio(accent, foreground) >= 4.5);
        Assert.True(ThemeColorUtility.ContrastRatio(companion, foreground) >=
                    ThemeColorUtility.ContrastRatio(accent, foreground));
    }

    [Fact]
    public void RelativeLuminanceIsBounded()
    {
        Assert.Equal(0d, ThemeColorUtility.RelativeLuminance(new RgbColor(0, 0, 0)), 6);
        Assert.Equal(1d, ThemeColorUtility.RelativeLuminance(new RgbColor(255, 255, 255)), 6);
    }
}
