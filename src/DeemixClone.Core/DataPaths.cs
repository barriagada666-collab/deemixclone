namespace DeemixClone.Core;

/// <summary>Rutas persistentes estables, independientes del directorio de instalación.</summary>
public static class DataPaths
{
    public const string AppFolderName = "DeemixClone";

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

    public static string GetLogFile(string root) => Path.Combine(GetUserDataDirectory(root), "deemixclone.log");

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
        File.AppendAllText(logFile, line);
    }
}
