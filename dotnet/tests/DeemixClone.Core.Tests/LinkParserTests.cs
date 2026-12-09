using DeemixClone.Core;
using Xunit;

namespace DeemixClone.Core.Tests;

public sealed class LinkParserTests
{
    [Theory]
    [InlineData("USUM71922123", LinkSource.Isrc, LinkType.Track)]
    [InlineData("https://www.deezer.com/track/3134036", LinkSource.Deezer, LinkType.Track)]
    [InlineData("https://www.deezer.com/es/album/12345", LinkSource.Deezer, LinkType.Album)]
    [InlineData("https://open.spotify.com/playlist/37i9dQZF1DXcBWIGoYBM5M", LinkSource.Spotify, LinkType.Playlist)]
    [InlineData("https://music.apple.com/cl/album/x/12345?i=67890", LinkSource.Apple, LinkType.Track)]
    [InlineData("https://youtu.be/dQw4w9WgXcQ", LinkSource.YouTube, LinkType.Track)]
    [InlineData("C:/music/tema.flac", LinkSource.Direct, LinkType.Track)]
    [InlineData("texto sin sentido", LinkSource.Unknown, LinkType.Unknown)]
    public void Parse_DetectaOrigenYTipo(string input, LinkSource source, LinkType type)
    {
        var result = LinkParser.Parse(input);
        Assert.Equal(source, result.Source);
        Assert.Equal(type, result.Type);
        Assert.Equal(input.Trim(), result.OriginalUrl);
    }

    [Fact]
    public void Parse_NormalizaIsrcAMayusculas()
    {
        var result = LinkParser.Parse("usum71922123");
        Assert.Equal("USUM71922123", result.Id);
    }
}
