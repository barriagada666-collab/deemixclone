using System.Text.RegularExpressions;

namespace DeemixClone.Core;

/// <summary>
/// Interpreta enlaces de Deezer, Spotify, Apple Music, YouTube, ISRC y archivos directos.
/// Equivalente funcional de <c>deezerService.parseLink</c> en la versión React original.
/// REPAIR (M4): parseo estricto por <see cref="Uri"/> + allowlist exacta de
/// host y validación de segmentos/IDs. Antes, regexes sin anclar clasificaban
/// como Deezer textos como "https://evil-deezer.com/track/123" o cualquier
/// frase que contuviera "deezer.com/track/…".
/// </summary>
public static partial class LinkParser
{
    [GeneratedRegex(@"^[A-Z]{2}[A-Z0-9]{3}[0-9]{7}$", RegexOptions.IgnoreCase)]
    private static partial Regex IsrcRegex();

    [GeneratedRegex(@"^[A-Za-z0-9]{22}$")]
    private static partial Regex SpotifyIdRegex();

    [GeneratedRegex(@"^[A-Za-z0-9_-]{11}$")]
    private static partial Regex YouTubeIdRegex();

    [GeneratedRegex(@"^\d+$")]
    private static partial Regex NumericIdRegex();

    private static readonly string[] DirectExtensions = [".mp3", ".flac", ".wav", ".m4a", ".ogg", ".aac"];

    public static ParsedLink Parse(string? input)
    {
        var trimmed = input?.Trim() ?? string.Empty;

        if (IsrcRegex().IsMatch(trimmed))
            return new ParsedLink(LinkType.Track, LinkSource.Isrc, trimmed.ToUpperInvariant(), null, trimmed);

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) && !string.IsNullOrEmpty(uri.Host))
        {
            var host = uri.Host.ToLowerInvariant();

            if (IsHostOrSubdomain(host, "deezer.com"))
            {
                var parsed = ParseTypedIdPath(uri, ["track", "album", "artist", "playlist"], NumericIdRegex());
                if (parsed is not null)
                    return new ParsedLink(parsed.Value.Type, LinkSource.Deezer, parsed.Value.Id, null, trimmed);
                return Unknown(trimmed);
            }

            if (host == "open.spotify.com")
            {
                var parsed = ParseTypedIdPath(uri, ["track", "album", "artist", "playlist"], SpotifyIdRegex());
                if (parsed is not null)
                    return new ParsedLink(parsed.Value.Type, LinkSource.Spotify, parsed.Value.Id, null, trimmed);
                return Unknown(trimmed);
            }

            if (host == "music.apple.com")
            {
                return ParseApple(uri, trimmed);
            }

            if (host == "youtube.com" || host == "www.youtube.com" || host == "m.youtube.com")
            {
                var yt = ParseYouTube(uri);
                return yt is not null
                    ? new ParsedLink(LinkType.Track, LinkSource.YouTube, yt, null, trimmed)
                    : Unknown(trimmed);
            }

            if (host == "youtu.be")
            {
                var segments = PathSegments(uri);
                if (segments.Length == 1 && YouTubeIdRegex().IsMatch(segments[0]))
                    return new ParsedLink(LinkType.Track, LinkSource.YouTube, segments[0], null, trimmed);
                return Unknown(trimmed);
            }

            if (uri.Scheme == "file")
            {
                return IsDirectFile(uri.LocalPath)
                    ? new ParsedLink(LinkType.Track, LinkSource.Direct, null, uri.LocalPath, trimmed)
                    : Unknown(trimmed);
            }

            // REPAIR (M4): una URL http(s)/ftp de un host no reconocido NO es
            // un archivo directo (antes "https://servidor/cancion.mp3" lo era
            // y el downloader fallaba con un mensaje engañoso).
            return Unknown(trimmed);
        }

        if (IsDirectFile(trimmed))
            return new ParsedLink(LinkType.Track, LinkSource.Direct, null, trimmed, trimmed);

        return Unknown(trimmed);
    }

    private static ParsedLink ParseApple(Uri uri, string original)
    {
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        var trackId = query["i"];
        if (!string.IsNullOrEmpty(trackId) && NumericIdRegex().IsMatch(trackId))
            return new ParsedLink(LinkType.Track, LinkSource.Apple, trackId, null, original);

        // Sin ?i= es el álbum: último segmento numérico de la ruta.
        var segments = PathSegments(uri);
        var albumId = segments.LastOrDefault(s => NumericIdRegex().IsMatch(s));
        return albumId is not null
            ? new ParsedLink(LinkType.Album, LinkSource.Apple, albumId, null, original)
            : Unknown(original);
    }

    private static string? ParseYouTube(Uri uri)
    {
        var segments = PathSegments(uri);
        if (segments.Length >= 2 && segments[0] == "shorts" && YouTubeIdRegex().IsMatch(segments[1]))
            return segments[1];

        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        var v = query["v"];
        return !string.IsNullOrEmpty(v) && YouTubeIdRegex().IsMatch(v) ? v : null;
    }

    private static (LinkType Type, string Id)? ParseTypedIdPath(Uri uri, string[] types, Regex idRegex)
    {
        var segments = PathSegments(uri);
        var index = 0;

        // Prefijo de idioma opcional: "en", "es", "intl-es", …
        if (segments.Length > 0 && (segments[0].Length == 2 || segments[0].StartsWith("intl-", StringComparison.OrdinalIgnoreCase)))
            index++;

        if (index + 1 >= segments.Length) return null;

        var typeSegment = segments[index].ToLowerInvariant();
        if (!types.Contains(typeSegment)) return null;

        var id = segments[index + 1];
        return idRegex.IsMatch(id) ? (ToType(typeSegment), id) : null;
    }

    private static string[] PathSegments(Uri uri) =>
        uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

    private static bool IsHostOrSubdomain(string host, string domain) =>
        host == domain || host.EndsWith("." + domain, StringComparison.Ordinal);

    private static ParsedLink Unknown(string original) =>
        new(LinkType.Unknown, LinkSource.Unknown, null, original, original);

    private static bool IsDirectFile(string value)
    {
        if (value.Contains("://", StringComparison.Ordinal)) return false;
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
