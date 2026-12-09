namespace DeemixClone.Core;

/// <summary>Origen de un enlace reconocido por el parser.</summary>
public enum LinkSource
{
    Deezer,
    Spotify,
    Apple,
    YouTube,
    Isrc,
    Direct,
    Unknown
}

/// <summary>Tipo de recurso referenciado por un enlace.</summary>
public enum LinkType
{
    Track,
    Album,
    Artist,
    Playlist,
    Unknown
}

/// <summary>Resultado del análisis de un enlace o identificador ISRC.</summary>
public sealed record ParsedLink(
    LinkType Type,
    LinkSource Source,
    string? Id,
    string? Query,
    string OriginalUrl);

/// <summary>Pista musical del catálogo local.</summary>
public sealed record Track(
    string Id,
    string Title,
    string Artist,
    string Album,
    int DurationSeconds,
    string SourceUrl);

/// <summary>Elemento de la cola de descarga con su estado.</summary>
public enum DownloadStatus
{
    Queued,
    Downloading,
    Completed,
    Failed
}

/// <summary>Trabajo de descarga pendiente o finalizado.</summary>
public sealed class DownloadItem
{
    public ParsedLink Link { get; }
    public DownloadStatus Status { get; internal set; } = DownloadStatus.Queued;
    public string? LocalPath { get; internal set; }
    public string? Error { get; internal set; }

    public DownloadItem(ParsedLink link)
    {
        ArgumentNullException.ThrowIfNull(link);
        Link = link;
    }
}
