using Xunit;
using NexaIsland.Core.Shell;

namespace NexaIsland.Core.Tests;

public sealed class IslandSizingPolicyTests
{
    [Theory]
    [InlineData(1366, 728)]
    [InlineData(1920, 1040)]
    [InlineData(3840, 2100)]
    public void DefaultSizesStayWithinResponsiveRanges(double width, double height)
    {
        var sizes = IslandSizingPolicy.Calculate(width, height);

        Assert.InRange(sizes.Compact.Width, 360, 520);
        Assert.InRange(sizes.Expanded.Width, 680, 860);
        Assert.InRange(sizes.Expanded.Height, 420, 560);
        Assert.Equal(1d, sizes.UiScale);
    }

    [Theory]
    [InlineData(IslandUiSize.Small, 0.9)]
    [InlineData(IslandUiSize.Medium, 1.0)]
    [InlineData(IslandUiSize.Large, 1.1)]
    public void UserSizePreferenceReturnsOneConsistentScale(IslandUiSize option, double expectedScale)
    {
        var sizes = IslandSizingPolicy.Calculate(1920, 1080, option);

        Assert.Equal(expectedScale, sizes.UiScale, 3);
        Assert.True(sizes.Compact.Width > 0);
        Assert.True(sizes.Expanded.Width > 0);
    }

    [Theory]
    [InlineData(480, 320, IslandUiSize.Large)]
    [InlineData(1366, 768, IslandUiSize.Medium)]
    [InlineData(3840, 2160, IslandUiSize.Large)]
    public void NoWindowExceedsNinetyPercentOfWorkArea(double width, double height, IslandUiSize option)
    {
        var sizes = IslandSizingPolicy.Calculate(width, height, option);
        var compactWidth = sizes.Compact.Width * sizes.UiScale;
        var compactHeight = sizes.Compact.Height * sizes.UiScale;
        var expandedWidth = sizes.Expanded.Width * sizes.UiScale;
        var expandedHeight = sizes.Expanded.Height * sizes.UiScale;

        Assert.InRange(compactWidth, 0, width * 0.90 + 0.001);
        Assert.InRange(compactHeight, 0, height * 0.90 + 0.001);
        Assert.InRange(expandedWidth, 0, width * 0.90 + 0.001);
        Assert.InRange(expandedHeight, 0, height * 0.90 + 0.001);
    }

    [Fact]
    public void RejectsInvalidWorkAreaDimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => IslandSizingPolicy.Calculate(0, 800));
        Assert.Throws<ArgumentOutOfRangeException>(() => IslandSizingPolicy.Calculate(1200, double.NaN));
    }
}
