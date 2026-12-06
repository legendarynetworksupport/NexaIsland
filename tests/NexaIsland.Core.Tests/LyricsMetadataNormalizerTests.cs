using NexaIsland.Core.Lyrics;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class LyricsMetadataNormalizerTests
{
    [Theory]
    [InlineData("Song Name (Official Music Video)", "Song Name")]
    [InlineData("Song Name [Official Audio]", "Song Name")]
    [InlineData("Song Name - Official Video", "Song Name")]
    [InlineData("Song Name (Lyrics Video)", "Song Name")]
    [InlineData("Song Name [Visualizer]", "Song Name")]
    [InlineData("Song Name (HD) [4K]", "Song Name")]
    public void RemovesCommonVideoPlatformSuffixes(string input, string expected)
    {
        Assert.Equal(expected, LyricsMetadataNormalizer.NormalizeTrackTitle(input));
    }

    [Theory]
    [InlineData("  Song   Name  ", "Song Name")]
    [InlineData("Song Name (Live at Venue)", "Song Name (Live at Venue)")]
    [InlineData("Song Name - Remastered 2011", "Song Name - Remastered 2011")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void PreservesMeaningfulTrackMetadata(string? input, string expected)
    {
        Assert.Equal(expected, LyricsMetadataNormalizer.NormalizeTrackTitle(input));
    }

    [Theory]
    [InlineData("Artist - Topic", "Artist")]
    [InlineData("Artist  Name", "Artist Name")]
    [InlineData("Artist feat. Guest", "Artist feat. Guest")]
    [InlineData(null, "")]
    public void NormalizesArtistMetadata(string? input, string expected)
    {
        Assert.Equal(expected, LyricsMetadataNormalizer.NormalizeArtist(input));
    }
}
