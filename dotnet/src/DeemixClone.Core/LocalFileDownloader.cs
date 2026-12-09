namespace DeemixClone.Core;

/// <summary>
/// Descarga local incluida en el núcleo funcional de v1.0.0: copia un archivo
/// existente al directorio de descargas. La descarga remota no está implementada.
/// </summary>
public static class LocalFileDownloader
{
    public static string Download(ParsedLink link, string downloadsDirectory)
    {
        ArgumentNullException.ThrowIfNull(link);
        if (string.IsNullOrWhiteSpace(downloadsDirectory))
            throw new ArgumentException("El directorio de descargas no puede estar vacío.", nameof(downloadsDirectory));

        // REPAIR (M5): mensajes separados por causa (remoto no implementado
        // vs. archivo local inexistente).
        if (link.Source != LinkSource.Direct)
            throw new InvalidOperationException("Descarga remota no implementada en v1.0.0. Proporcione la ruta de un archivo local.");
        if (string.IsNullOrWhiteSpace(link.Query) || !File.Exists(link.Query))
            throw new FileNotFoundException($"No se encontró el archivo local: {link.Query}", link.Query);

        Directory.CreateDirectory(downloadsDirectory);
        var destination = ResolveDestination(link.Query, downloadsDirectory);
        if (destination is null)
        {
            // REPAIR (M1): el archivo ya está en el directorio de destino.
            return Path.GetFullPath(link.Query);
        }

        // REPAIR (M1/A4): copiar a temporal y mover — nunca dejar un destino
        // truncado visible como válido si el proceso muere a mitad de copia.
        var temp = Path.Combine(downloadsDirectory, $".{Guid.NewGuid():N}.tmp");
        try
        {
            File.Copy(link.Query, temp, false);
            File.Move(temp, destination);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
        return destination;
    }

    /// <summary>Copia asíncrona cancelable; en cancelación no queda destino parcial.</summary>
    public static async Task<string> DownloadAsync(ParsedLink link, string downloadsDirectory, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(link);
        if (string.IsNullOrWhiteSpace(downloadsDirectory))
            throw new ArgumentException("El directorio de descargas no puede estar vacío.", nameof(downloadsDirectory));
        if (link.Source != LinkSource.Direct)
            throw new InvalidOperationException("Descarga remota no implementada en v1.0.0. Proporcione la ruta de un archivo local.");
        if (string.IsNullOrWhiteSpace(link.Query) || !File.Exists(link.Query))
            throw new FileNotFoundException($"No se encontró el archivo local: {link.Query}", link.Query);

        Directory.CreateDirectory(downloadsDirectory);
        var destination = ResolveDestination(link.Query, downloadsDirectory);
        if (destination is null)
        {
            return Path.GetFullPath(link.Query);
        }

        var temp = Path.Combine(downloadsDirectory, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var source = new FileStream(link.Query, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
            await using (var target = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await source.CopyToAsync(target, cancellationToken);
                await target.FlushAsync(cancellationToken);
            }
            File.Move(temp, destination);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
        return destination;
    }

    private static string? ResolveDestination(string sourcePath, string downloadsDirectory)
    {
        var sourceFull = Path.GetFullPath(sourcePath);
        var fileName = Path.GetFileName(sourceFull);
        var destination = Path.Combine(downloadsDirectory, fileName);

        // REPAIR (M1): auto-copia → se reporta el propio archivo como destino.
        if (string.Equals(sourceFull, Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
            return null;

        // REPAIR (M1): nombre ocupado por OTRO archivo → destino único
        // "tema (1).mp3", "tema (2).mp3"… en vez de sobrescribir en silencio.
        if (!File.Exists(destination))
            return destination;

        var name = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        for (var i = 1; ; i++)
        {
            var candidate = Path.Combine(downloadsDirectory, $"{name} ({i}){extension}");
            if (!File.Exists(candidate))
                return candidate;
        }
    }
}
