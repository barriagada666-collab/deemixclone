using System.Text.RegularExpressions;

namespace DeemixClone.Core;

/// <summary>
/// Interpreta enlaces de Deezer, Spotify, Apple Music, YouTube, ISRC y archivos directos.
/// Equivalente funcional de <c>deezerService.parseLink</c> en la versión React original.
/// </summary>
public static partial class LinkParser
{
    [GeneratedRegex(@"^[A-Z]{2}[A-Z0-9]{3}[0-9]{7}$", RegexOptions.IgnoreCase)]
    private static partial Regex IsrcRegex();

    [GeneratedRegex(@"deezer\.com/(?:[a-z]{2}/)?(track|album|artist|playlist)/(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex DeezerRegex();

    [GeneratedRegex(@"open\.spotify\.com/(?:intl-[a-z]{2}/)?(track|album|artist|playlist)/([\w]+)", RegexOptions.IgnoreCase)]
    private static partial Regex SpotifyRegex();

    [GeneratedRegex(@"music\.apple\.com/[^?]*\?.*i=(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex AppleRegex();

    [GeneratedRegex(@"(?:youtube\.com/watch\?v=|youtu\.be/)([\w-]{11})", RegexOptions.IgnoreCase)]
    private static partial Regex YouTubeRegex();

    private static readonly string[] DirectExtensions = [".mp3", ".flac", ".wav", ".m4a", ".ogg", ".aac"];

    public static ParsedLink Parse(string? input)
    {
        var trimmed = input?.Trim() ?? string.Empty;

        if (IsrcRegex().IsMatch(trimmed))
            return new ParsedLink(LinkType.Track, LinkSource.Isrc, trimmed.ToUpperInvariant(), null, trimmed);

        var deezer = DeezerRegex().Match(trimmed);
        if (deezer.Success)
            return new ParsedLink(ToType(deezer.Groups[1].Value), LinkSource.Deezer, deezer.Groups[2].Value, null, trimmed);

        var spotify = SpotifyRegex().Match(trimmed);
        if (spotify.Success)
            return new ParsedLink(ToType(spotify.Groups[1].Value), LinkSource.Spotify, spotify.Groups[2].Value, null, trimmed);

        var apple = AppleRegex().Match(trimmed);
        if (apple.Success)
            return new ParsedLink(LinkType.Track, LinkSource.Apple, apple.Groups[1].Value, null, trimmed);

        var youtube = YouTubeRegex().Match(trimmed);
        if (youtube.Success)
            return new ParsedLink(LinkType.Track, LinkSource.YouTube, youtube.Groups[1].Value, null, trimmed);

        if (IsDirectFile(trimmed))
            return new ParsedLink(LinkType.Track, LinkSource.Direct, null, trimmed, trimmed);

        return new ParsedLink(LinkType.Unknown, LinkSource.Unknown, null, trimmed, trimmed);
    }

    private static bool IsDirectFile(string value)
    {
        if (value.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase)) return false;
        return DirectExtensions.Any(ext => value.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
    }

    private static LinkType ToType(string value) => value.ToLowerInvariant() switch
    {
        "track" => LinkType.Track,
        "album" => LinkType.Album,
        "artist" => LinkType.Artist,
        "playlist" => LinkType.Playlist,
        _ => LinkType.Unknown
    };
}
