using System.Threading;
using System.Windows.Forms;

namespace DeemixClone.UI;

internal static class Program
{
    // Debe coincidir con AppMutex en installer/DeemixClone.iss para que
    // Inno Setup pueda cerrar la aplicación antes de actualizarla.
    private const string AppMutexName = "DeemixClone";

    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, AppMutexName, out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show("Ya hay una instancia de DeemixClone en ejecución.", "DeemixClone",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        GC.KeepAlive(mutex);
    }
}
