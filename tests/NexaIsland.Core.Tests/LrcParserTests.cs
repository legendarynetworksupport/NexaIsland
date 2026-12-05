using NexaIsland.Core.Lyrics;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class LrcParserTests
{
    [Fact] public void EmptyInputReturnsNoLines() => Assert.Empty(LrcParser.Parse(""));
    [Fact] public void NullInputReturnsNoLines() => Assert.Empty(LrcParser.Parse(null));
    [Fact] public void ParsesWholeSecondTimestamp() => Assert.Equal(TimeSpan.FromSeconds(12), Assert.Single(LrcParser.Parse("[00:12]hello")).Time);
    [Fact] public void ParsesOneDigitFractionAsTenths() => Assert.Equal(TimeSpan.FromMilliseconds(12500), Assert.Single(LrcParser.Parse("[00:12.5]hello")).Time);
    [Fact] public void ParsesTwoDigitFractionAsHundredths() => Assert.Equal(TimeSpan.FromMilliseconds(12340), Assert.Single(LrcParser.Parse("[00:12.34]hello")).Time);
    [Fact] public void ParsesThreeDigitFractionAsMilliseconds() => Assert.Equal(TimeSpan.FromMilliseconds(12345), Assert.Single(LrcParser.Parse("[00:12.345]hello")).Time);
    [Fact] public void ParsesMultipleTimestampsOnOneLine() => Assert.Equal(2, LrcParser.Parse("[00:01.00][00:02.00]Hello").Count);
    [Fact] public void ReusesTextForMultipleTimestamps() => Assert.All(LrcParser.Parse("[00:01][00:02]Hello"), line => Assert.Equal("Hello", line.Text));
    [Fact] public void AppliesPositiveOffset() => Assert.Equal(TimeSpan.FromMilliseconds(1500), Assert.Single(LrcParser.Parse("[offset:500]\n[00:01]hello")).Time);
    [Fact] public void AppliesNegativeOffsetAndClampsAtZero() => Assert.Equal(TimeSpan.Zero, Assert.Single(LrcParser.Parse("[offset:-500]\n[00:00.2]hello")).Time);
    [Fact] public void IgnoresMetadataTags() => Assert.Single(LrcParser.Parse("[ar:Artist]\n[ti:Song]\n[00:01]hello"));
    [Fact] public void EmptyLyricLineUsesMusicNote() => Assert.Equal("♪", Assert.Single(LrcParser.Parse("[00:01]")).Text);
    [Fact] public void SortsOutOfOrderLines() => Assert.Equal(new[] { 1, 2 }, LrcParser.Parse("[00:02]b\n[00:01]a").Select(x => x.Time.Seconds));
    [Fact] public void StableSortKeepsSameTimestampOrder() => Assert.Equal(new[] { "a", "b" }, LrcParser.Parse("[00:01]a\n[00:01]b").Select(x => x.Text));
    [Fact] public void IgnoresInvalidSeconds() => Assert.Empty(LrcParser.Parse("[00:99]bad"));
    [Fact] public void AcceptsLongMinuteValues() => Assert.Equal(TimeSpan.FromMinutes(120), Assert.Single(LrcParser.Parse("[120:00]hello")).Time);
    [Fact] public void AcceptsColonLineEndings() => Assert.Equal(2, LrcParser.Parse("[00:01]a\r[00:02]b").Count);
}
