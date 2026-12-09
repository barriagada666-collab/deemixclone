using Avalonia;
using DeemixClone.UI;

public static class Program
{
    public static void Main(string[] args)
    {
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
