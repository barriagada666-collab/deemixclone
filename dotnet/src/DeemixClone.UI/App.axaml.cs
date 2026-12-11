using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using DeemixClone.Core;

namespace DeemixClone.UI;

public class App : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();

        // Captura de excepciones no controladas del hilo de UI (se registran
        // en el log y la app sigue viva cuando es posible).
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            try
            {
                DataPaths.AppendLog($"uiUnhandledException: {e.Exception.ToString().Replace(Environment.NewLine, " | ")}");
            }
            catch
            {
                // Nunca enmascarar el error original.
            }
            Console.Error.WriteLine(e.Exception);
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime)
        {
            desktopLifetime.MainWindow = new MainWindow();
        }
    }
}
