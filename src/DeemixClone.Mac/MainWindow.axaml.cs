using Avalonia.Controls;
using Avalonia.Media;

namespace DeemixClone.Mac;

public class MainWindow : Window
{
    public MainWindow()
    {
        Title = "DeemixClone";
        Width = 900;
        Height = 600;
        Content = new TextBlock
        {
            Text = "DeemixClone v1.0.0 — .NET 11 macOS (M1, universal).\n\nEsta es la distribución nativa de macOS construida sobre el mismo Core (net11.0) con Avalonia.\n\nLa integración completa del player (descarga, conversión FLAC/320 kbps, etiquetas Vorbis, reproducción MP3/FLAC, ecualizador, letras sincronizadas, cuentas y Gemini) se publica en las próximas entregas de la línea .NET 11.",
            Margin = new Avalonia.Thickness(20),
            TextWrapping = TextWrapping.Wrap
        };
    }
}
