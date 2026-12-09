using System.Text;

namespace DeemixClone.Core;

/// <summary>
/// Escribe etiquetas ID3v1 (128 bytes al final del archivo) para MP3.
/// No implementa FLAC/Vorbis comments en esta versión.
/// </summary>
public static class MetadataTagger
{
    private const int TagSize = 128;

    public static void WriteId3v1(string path, Track track)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(track);

        // REPAIR (M3): nunca etiquetar un archivo que no sea .mp3 (antes un
        // .wav escrito a mano quedaba corrupto con un tag anexado).
        if (!string.Equals(Path.GetExtension(path), ".mp3", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("El archivo debe tener extensión .mp3 para escribir etiquetas ID3v1.", nameof(path));

        if (!File.Exists(path))
            throw new FileNotFoundException("No se encontró el archivo de audio.", path);

        // REPAIR (M2): validar campos ANTES de abrir el archivo. El texto
        // no-ASCII se rechaza en vez de convertirse silenciosamente en '?'
        // (Encoding.ASCII corrompía "Canción"/"José" sin avisar).
        ValidateField(track.Title, nameof(track.Title));
        ValidateField(track.Artist, nameof(track.Artist));
        ValidateField(track.Album, nameof(track.Album));

        var tag = new byte[TagSize];
        WriteAscii(tag, 0, 3, "TAG");
        WriteAscii(tag, 3, 30, track.Title);
        WriteAscii(tag, 33, 30, track.Artist);
        WriteAscii(tag, 63, 30, track.Album);
        // 93-96: año; 97-124: comentario; 125: separador ID3v1.1 (0); 126: pista (0).
        // REPAIR (B1): el género es el byte 127 (255 = sin género), no 125.
        tag[127] = 255;

        using var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite);
        if (stream.Length >= TagSize)
        {
            stream.Seek(-TagSize, SeekOrigin.End);
            var buffer = new byte[TagSize];
            stream.ReadExactly(buffer);
            if (Encoding.ASCII.GetString(buffer, 0, 3) == "TAG")
                stream.SetLength(stream.Length - TagSize);
        }

        stream.Seek(0, SeekOrigin.End);
        stream.Write(tag);
    }

    public static bool HasId3v1(string path)
    {
        if (!File.Exists(path)) return false;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
        if (stream.Length < TagSize) return false;
        stream.Seek(-TagSize, SeekOrigin.End);
        var buffer = new byte[3];
        stream.ReadExactly(buffer);
        return Encoding.ASCII.GetString(buffer) == "TAG";
    }

    public static (string Title, string Artist, string Album)? ReadId3v1(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;

        // REPAIR (B2): una sola apertura — antes HasId3v1 abría el archivo y
        // este método lo reabría, con una ventana de carrera entre ambas.
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
        if (stream.Length < TagSize) return null;
        stream.Seek(-TagSize, SeekOrigin.End);
        var buffer = new byte[TagSize];
        stream.ReadExactly(buffer);
        if (Encoding.ASCII.GetString(buffer, 0, 3) != "TAG") return null;
        return (ReadAscii(buffer, 3, 30), ReadAscii(buffer, 33, 30), ReadAscii(buffer, 63, 30));
    }

    private static void ValidateField(string? value, string paramName)
    {
        ArgumentNullException.ThrowIfNull(value, paramName);
        if (value.Any(c => c > 127))
            throw new ArgumentException(
                "El texto contiene caracteres no-ASCII, que ID3v1 no puede representar sin corromperlos. " +
                "Reemplace los caracteres acentuados/eñes antes de etiquetar.", paramName);
        if (Encoding.ASCII.GetByteCount(value) > 30)
            throw new ArgumentException("El valor supera los 30 bytes permitidos por ID3v1.", paramName);
    }

    private static void WriteAscii(byte[] target, int offset, int length, string value)
    {
        var bytes = Encoding.ASCII.GetBytes(value);
        if (bytes.Length > length)
            throw new ArgumentException($"El valor supera los {length} bytes permitidos por ID3v1.", nameof(value));
        Array.Clear(target, offset, length);
        bytes.CopyTo(target, offset);
    }

    private static string ReadAscii(byte[] source, int offset, int length)
    {
        var end = offset;
        while (end < offset + length && source[end] != 0) end++;
        return Encoding.ASCII.GetString(source, offset, end - offset).Trim();
    }
}
