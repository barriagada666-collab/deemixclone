namespace DeemixClone.Core;

/// <summary>
/// Catálogo local de ejemplo. Sustituye al catálogo inicial de <c>musicCatalog.ts</c>
/// de la aplicación React; no consulta servicios remotos.
/// </summary>
public static class LocalCatalog
{
    public static IReadOnlyList<Track> Tracks { get; } =
    [
        new Track("t1", "Midnight City", "M83", "Hurry Up, We're Dreaming", 244, "deezer:track/3134036"),
        new Track("t2", "Weightless", "Marconi Union", "Ambient Transmissions", 480, "deezer:track/1201346"),
        new Track("t3", "Clair de Lune", "Claude Debussy", "Suite Bergamasque", 300, "direct:clair-de-lune.flac")
    ];

    public static IReadOnlyList<string> Artists { get; } = ["M83", "Marconi Union", "Claude Debussy"];

    public static IReadOnlyList<string> Albums { get; } =
    [
        "Hurry Up, We're Dreaming",
        "Ambient Transmissions",
        "Suite Bergamasque"
    ];

    public static IReadOnlyList<string> Playlists { get; } = ["Favoritos", "Para dormir", "Clásicos"];

    public static Track? FindById(string id) => Tracks.FirstOrDefault(t => t.Id == id);

    public static IReadOnlyList<Track> Search(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return Tracks;
        var term = text.Trim();
        return Tracks.Where(t =>
                t.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.Artist.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.Album.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
