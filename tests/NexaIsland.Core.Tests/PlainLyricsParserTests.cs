using NexaIsland.Core.Lyrics;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class PlainLyricsParserTests
{
    [Fact]
    public void EmptyOrWhitespaceInputReturnsNoLines()
    {
        Assert.Empty(PlainLyricsParser.Parse(null));
        Assert.Empty(PlainLyricsParser.Parse(""));
        Assert.Empty(PlainLyricsParser.Parse(" \r\n\t "));
    }

    [Fact]
    public void NormalizesWindowsAndLegacyLineEndings()
    {
        var lines = PlainLyricsParser.Parse("first\r\nsecond\rthird");
        Assert.Equal(new[] { "first", "second", "third" }, lines);
    }

    [Fact]
    public void RemovesUtf8BomAndOuterBlankLines()
    {
        var lines = PlainLyricsParser.Parse("\uFEFF\r\n first \r\nsecond\r\n");
        Assert.Equal(new[] { "first", "second" }, lines);
    }

    [Fact]
    public void PreservesBlankLinesBetweenStanzas()
    {
        var lines = PlainLyricsParser.Parse("first line\n\nsecond stanza");
        Assert.Equal(new[] { "first line", "", "second stanza" }, lines);
    }

    [Fact]
    public void TrimsEachLineWithoutChangingItsText()
    {
        var lines = PlainLyricsParser.Parse("  first line  \n\tsecond line\t");
        Assert.Equal(new[] { "first line", "second line" }, lines);
    }
}
