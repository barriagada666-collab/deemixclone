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
        if (!File.Exists(path))
            throw new FileNotFoundException("No se encontró el archivo de audio.", path);

        var tag = new byte[TagSize];
        WriteAscii(tag, 0, 3, "TAG");
        WriteAscii(tag, 3, 30, track.Title);
        WriteAscii(tag, 33, 30, track.Artist);
        WriteAscii(tag, 63, 30, track.Album);
        // 93-96: año; 97-126: comentario; 126: género. Se dejan en cero.
        tag[125] = 0;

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
        if (!HasId3v1(path)) return null;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
        stream.Seek(-TagSize, SeekOrigin.End);
        var buffer = new byte[TagSize];
        stream.ReadExactly(buffer);
        return (ReadAscii(buffer, 3, 30), ReadAscii(buffer, 33, 30), ReadAscii(buffer, 63, 30));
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
