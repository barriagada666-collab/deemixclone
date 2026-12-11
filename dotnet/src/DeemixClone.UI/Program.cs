using Avalonia;
using DeemixClone.Core;
using DeemixClone.UI;

public static class Program
{
    /// <summary>Registro centralizado de errores (nunca relanza el fallo).</summary>
    private static void LogCrash(string kind, Exception? error)
    {
        var detail = error?.ToString() ?? "unknown error";
        Console.Error.WriteLine($"{kind}: {detail}");
        try
        {
            DataPaths.AppendLog($"{kind}: {detail.Replace(Environment.NewLine, " | ")}");
        }
        catch
        {
            // El registro de errores nunca debe enmascarar el error original.
        }
    }

    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            LogCrash("uncaughtException", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            LogCrash("unobservedTaskException", e.Exception);
            e.SetObserved();
        };

        // REPAIR (B4): instancia única por máquina. Dos instancias
        // simultáneas amplifican las carreras de cola y de log.
        using var mutex = new Mutex(initiallyOwned: false, "DeemixClone-SingleInstance", out var createdNew);
        if (!createdNew)
        {
            return;
        }

        try
        {
            mutex.WaitOne();
            try
            {
                AppBuilder.Configure<App>()
                    .UsePlatformDetect()
                    .LogToTrace()
                    .StartWithClassicDesktopLifetime(args);
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
        catch (AbandonedMutexException)
        {
            // La instancia anterior terminó sin liberar: esta pasa a ser la única.
            try { mutex.ReleaseMutex(); } catch { }
        }
    }
}
