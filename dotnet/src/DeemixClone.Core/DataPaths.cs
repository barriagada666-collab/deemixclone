namespace DeemixClone.Core;

/// <summary>Rutas persistentes estables, independientes del directorio de instalación.</summary>
public static class DataPaths
{
    public const string AppFolderName = "DeemixClone";

    private const long MaxLogBytes = 1_000_000;

    // REPAIR (A3): serializa escrituras concurrentes del log en este proceso
    // (antes se perdían líneas en silencio bajo paralelismo).
    private static readonly object LogGate = new();

    public static string UserDataDirectory => GetUserDataDirectory(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));

    public static string DownloadsDirectory => GetDownloadsDirectory(UserDataDirectory);

    public static string LogFile => GetLogFile(UserDataDirectory);

    public static string GetUserDataDirectory(string root)
    {
        if (string.IsNullOrWhiteSpace(root))
            throw new ArgumentException("La raíz de datos no puede estar vacía.", nameof(root));
        var path = Path.Combine(root, AppFolderName);
        Directory.CreateDirectory(path);
        return path;
    }

    public static string GetDownloadsDirectory(string root)
    {
        var path = Path.Combine(GetUserDataDirectory(root), "Downloads");
        Directory.CreateDirectory(path);
        return path;
    }

    public static string GetLogFile(string root) => GetLogFilePath(root);

    private static string GetLogFilePath(string root) => Path.Combine(GetUserDataDirectory(root), "deemixclone.log");

    public static void AppendLog(string message) => AppendLog(message, LogFile);

    public static void AppendLog(string message, string logFile)
    {
        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("El mensaje de log no puede estar vacío.", nameof(message));
        if (string.IsNullOrWhiteSpace(logFile))
            throw new ArgumentException("La ruta del log no puede estar vacía.", nameof(logFile));

        var directory = Path.GetDirectoryName(logFile);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var line = $"{DateTimeOffset.UtcNow:O} {message}{Environment.NewLine}";

        lock (LogGate)
        {
            RotateIfOversized(logFile);

            // REPAIR (A3): reintentos acotados ante uso compartido por otra
            // instancia/proceso en vez de perder la línea o lanzar al instante.
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    using var stream = new FileStream(logFile, FileMode.Append, FileAccess.Write, FileShare.Read);
                    using var writer = new StreamWriter(stream);
                    writer.Write(line);
                    return;
                }
                catch (IOException) when (attempt < 4)
                {
                    Thread.Sleep(25 * (attempt + 1));
                }
            }
        }
    }

    private static void RotateIfOversized(string logFile)
    {
        var info = new FileInfo(logFile);
        if (!info.Exists || info.Length < MaxLogBytes) return;

        var rotated = logFile + ".1";
        if (File.Exists(rotated)) File.Delete(rotated);
        File.Move(logFile, rotated);
    }
}
