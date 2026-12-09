namespace DeemixClone.Core;

/// <summary>
/// Descarga local incluida en el núcleo funcional de v1.0.0: copia un archivo
/// existente al directorio de descargas. La descarga remota no está implementada.
/// </summary>
public static class LocalFileDownloader
{
    public static string Download(ParsedLink link, string downloadsDirectory)
    {
        if (string.IsNullOrWhiteSpace(downloadsDirectory))
            throw new ArgumentException("El directorio de descargas no puede estar vacío.", nameof(downloadsDirectory));
        if (link.Source != LinkSource.Direct || string.IsNullOrWhiteSpace(link.Query) || !File.Exists(link.Query))
            throw new InvalidOperationException("Descarga remota no implementada en v1.0.0. Proporcione la ruta de un archivo local.");

        Directory.CreateDirectory(downloadsDirectory);
        var destination = Path.Combine(downloadsDirectory, Path.GetFileName(link.Query));
        File.Copy(link.Query, destination, true);
        return destination;
    }
}
