using NexaIsland.Core.Presentation;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class IslandSizingPolicyTests
{
    [Fact]
    public void UsesComfortableCompactAndExpandedSizesOnTypicalLaptop()
    {
        var sizes = IslandSizingPolicy.Calculate(1366, 768);

        Assert.InRange(sizes.Compact.Width, 360, 520);
        Assert.Equal(66, sizes.Compact.Height);
        Assert.InRange(sizes.Expanded.Width, 680, 860);
        Assert.InRange(sizes.Expanded.Height, 420, 560);
    }

    [Fact]
    public void NeverExceedsNinetyPercentOfSmallWorkArea()
    {
        var sizes = IslandSizingPolicy.Calculate(683, 384);

        Assert.True(sizes.Compact.Width <= 683 * 0.90);
        Assert.True(sizes.Compact.Height <= 384 * 0.90);
        Assert.True(sizes.Expanded.Width <= 683 * 0.90);
        Assert.True(sizes.Expanded.Height <= 384 * 0.90);
    }

    [Fact]
    public void ExpandedWidthGrowsWithLargeMonitorButStaysClamped()
    {
        var sizes = IslandSizingPolicy.Calculate(1920, 1080);

        Assert.Equal(825.6, sizes.Expanded.Width, 1);
        Assert.Equal(560, sizes.Expanded.Height);
    }

    [Theory]
    [InlineData("Small", 0.90)]
    [InlineData("Medium", 1.00)]
    [InlineData("Large", 1.10)]
    [InlineData("unknown", 1.00)]
    [InlineData(null, 1.00)]
    public void MapsUiSizePresetToConsistentScale(string? preset, double expected) =>
        Assert.Equal(expected, IslandSizingPolicy.GetUiScale(preset));

    [Theory]
    [InlineData(0, 768)]
    [InlineData(1366, 0)]
    [InlineData(double.NaN, 768)]
    [InlineData(1366, double.PositiveInfinity)]
    public void RejectsInvalidWorkArea(double width, double height) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => IslandSizingPolicy.Calculate(width, height));
}
