using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DeemixClone.Core;

namespace DeemixClone.Mac;

/// <summary>Ventana principal de DeemixClone (macOS). Construida por código, sin archivos .axaml de vista.</summary>
public class MainWindow : Window
{
    private readonly DownloadQueue _queue = new();
    private readonly PeakingEqualizer _equalizer = new();

    private readonly TextBox _searchInput = new();
    private readonly ListBox _catalogList = new();
    private readonly TextBox _linkInput = new();
    private readonly ListBox _queueList = new();
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Avalonia.Thickness(0, 8, 0, 0) };

    private readonly TextBox _tagPath = new();
    private readonly TextBox _tagTitle = new();
    private readonly TextBox _tagArtist = new();
    private readonly TextBox _tagAlbum = new();

    private readonly Slider[] _bandSliders = new Slider[3];
    private readonly TextBlock[] _bandLabels = new TextBlock[3];

    public MainWindow()
    {
        Title = "DeemixClone — .NET 11 (macOS universal)";
        Width = 980;
        Height = 640;
        MinWidth = 760;
        MinHeight = 480;

        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = "Catálogo", Content = BuildCatalogTab() });
        tabs.Items.Add(new TabItem { Header = "Descargas", Content = BuildDownloadsTab() });
        tabs.Items.Add(new TabItem { Header = "Etiquetas", Content = BuildTagsTab() });
        tabs.Items.Add(new TabItem { Header = "Ecualizador", Content = BuildEqualizerTab() });
        tabs.Items.Add(new TabItem { Header = "Acerca de", Content = BuildAboutTab() });

        var root = new DockPanel();
        DockPanel.SetDock(_status, Dock.Bottom);
        root.Children.Add(_status);
        root.Children.Add(tabs);
        Content = root;

        RefreshCatalog();
        SetStatus("Listo.");
    }

    private Control BuildCatalogTab()
    {
        _searchInput.KeyUp += (_, _) => RefreshCatalog();
        var panel = new StackPanel { Margin = new Avalonia.Thickness(12), Spacing = 8 };
        panel.Children.Add(_searchInput);
        panel.Children.Add(_catalogList);
        return panel;
    }

    private Control BuildDownloadsTab()
    {
        var addButton = new Button { Content = "Agregar enlace", HorizontalAlignment = HorizontalAlignment.Stretch };
        addButton.Click += (_, _) =>
        {
            var parsed = LinkParser.Parse(_linkInput.Text);
            _queue.Enqueue(parsed);
            RefreshQueue();
            _linkInput.Text = string.Empty;
            Log($"Enlace agregado: {parsed.Source}/{parsed.Type}");
            if (parsed.Source == LinkSource.Unknown)
            {
                SetStatus("El enlace no fue reconocido; se agregó como desconocido.");
            }
        };

        var processButton = new Button { Content = "Procesar siguiente", HorizontalAlignment = HorizontalAlignment.Stretch };
        processButton.Click += async (_, _) => await ProcessOneAsync();

        var processAllButton = new Button { Content = "Procesar todas (multihilo)", HorizontalAlignment = HorizontalAlignment.Stretch };
        processAllButton.Click += async (_, _) => await ProcessAllAsync();

        var note = new TextBlock
        {
            Text = "Cola de descargas + multihilo (máx. 4 hilos). En esta versión las descargas son de archivos locales; la descarga remota está documentada como brecha funcional.",
            TextWrapping = TextWrapping.Wrap,
        };

        var panel = new StackPanel { Margin = new Avalonia.Thickness(12), Spacing = 8 };
        panel.Children.Add(_linkInput);
        panel.Children.Add(addButton);
        panel.Children.Add(processButton);
        panel.Children.Add(processAllButton);
        panel.Children.Add(note);
        panel.Children.Add(_queueList);
        return panel;
    }

    private Control BuildTagsTab()
    {
        var browse = new Button { Content = "Seleccionar MP3…", HorizontalAlignment = HorizontalAlignment.Stretch };
        browse.Click += async (_, _) => await PickMp3Async();

        var write = new Button { Content = "Escribir etiquetas ID3v1", HorizontalAlignment = HorizontalAlignment.Stretch };
        write.Click += (_, _) =>
        {
            try
            {
                var track = new Track("manual", _tagTitle.Text ?? string.Empty, _tagArtist.Text ?? string.Empty, _tagAlbum.Text ?? string.Empty, 0, string.Empty);
                MetadataTagger.WriteId3v1(_tagPath.Text ?? string.Empty, track);
                Log("Etiquetas ID3v1 escritas correctamente.");
            }
            catch (Exception ex)
            {
                SetStatus($"Error al etiquetar: {ex.Message}");
            }
        };

        var note = new TextBlock { Text = "Solo MP3/ID3v1. FLAC/Vorbis no implementado en esta versión.", TextWrapping = TextWrapping.Wrap };

        var panel = new StackPanel { Margin = new Avalonia.Thickness(12), Spacing = 8 };
        panel.Children.Add(_tagPath);
        panel.Children.Add(browse);
        panel.Children.Add(_tagTitle);
        panel.Children.Add(_tagArtist);
        panel.Children.Add(_tagAlbum);
        panel.Children.Add(write);
        panel.Children.Add(note);
        return panel;
    }

    private Control BuildEqualizerTab()
    {
        var names = new[] { "Graves (80 Hz)", "Medios (400 Hz)", "Agudos (8000 Hz)" };
        var panel = new StackPanel { Margin = new Avalonia.Thickness(12), Spacing = 12 };

        for (var band = 0; band < 3; band++)
        {
            var index = band;
            var label = new TextBlock { Text = $"{names[band]}: 0 dB" };
            var slider = new Slider { Minimum = -12, Maximum = 12, Value = 0, TickFrequency = 1 };
            slider.PropertyChanged += (_, e) =>
            {
                if (e.Property == Slider.ValueProperty)
                {
                    var gain = (float)slider.Value;
                    _equalizer.SetGain(index, gain);
                    _bandLabels[index].Text = $"{names[index]}: {gain:+0;-0;0} dB";
                }
            };

            _bandSliders[band] = slider;
            _bandLabels[band] = label;
            panel.Children.Add(label);
            panel.Children.Add(slider);
        }

        panel.Children.Add(new TextBlock
        {
            Text = "Ecualizador peaking de 3 bandas (Core). La reproducción de audio no está integrada en esta versión.",
            TextWrapping = TextWrapping.Wrap,
        });
        return panel;
    }

    private Control BuildAboutTab()
    {
        var panel = new StackPanel { Margin = new Avalonia.Thickness(12), Spacing = 8 };
        panel.Children.Add(new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Text = "DeemixClone — .NET 11 / Avalonia 11 (macOS universal M1)\n\n"
                 + "Distribución zero-dependency: binario universal x86_64 + arm64 con el runtime de .NET 11 embebido (single-file).\n\n"
                 + "Incluye: catálogo local, cola de descargas multihilo, editor de etiquetas ID3v1 y ecualizador peaking de 3 bandas.\n\n"
                 + "Brechas documentadas: descarga remota desde servicios de música, conversión FLAC/320 kbps, etiquetas Vorbis, reproducción MP3/FLAC, letras sincronizadas, gestión de cuentas, integración Gemini y vistas de álbumes/artistas/playlists.",
        });
        return panel;
    }

    private async Task ProcessOneAsync()
    {
        try
        {
            var item = await Task.Run(() => _queue.ProcessOne(link => LocalFileDownloader.Download(link, DataPaths.DownloadsDirectory)));
            RefreshQueue();
            Log($"Descarga {item.Status}: {item.LocalPath ?? item.Error}");
        }
        catch (InvalidOperationException ex)
        {
            SetStatus(ex.Message);
        }
        catch (Exception ex)
        {
            SetStatus($"Error de descarga: {ex.Message}");
        }
    }

    private async Task ProcessAllAsync()
    {
        try
        {
            SetStatus("Procesando descargas en paralelo (máx. 4 hilos)…");
            var results = await _queue.ProcessAsync(
                link => Task.Run(() => LocalFileDownloader.Download(link, DataPaths.DownloadsDirectory)),
                maxDegreeOfParallelism: 4);
            RefreshQueue();
            var failures = results.Count(r => r.Status == DownloadStatus.Failed);
            Log(failures == 0
                ? $"Procesadas {results.Count} descarga(s) sin errores."
                : $"Procesadas {results.Count} descarga(s); {failures} con error. Revisa el detalle en la pestaña Descargas.");
        }
        catch (InvalidOperationException ex)
        {
            SetStatus(ex.Message);
        }
        catch (Exception ex)
        {
            SetStatus($"Error de descarga: {ex.Message}");
        }
    }

    private async Task PickMp3Async()
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                AllowMultiple = false,
                Title = "Seleccionar MP3",
                FileTypeFilter = [new FilePickerFileType("MP3") { Patterns = ["*.mp3"] }],
            });
            if (files.Count > 0)
            {
                _tagPath.Text = files[0].Path.LocalPath;
            }
        }
        catch (Exception ex)
        {
            SetStatus($"No se pudo abrir el selector de archivos: {ex.Message}");
        }
    }

    private void RefreshCatalog()
    {
        var query = _searchInput.Text;
        _catalogList.ItemsSource = LocalCatalog.Search(query)
            .Select(t => $"{t.Title} — {t.Artist} · {t.Album} ({t.DurationSeconds}s)")
            .ToArray();
    }

    private void RefreshQueue()
    {
        _queueList.ItemsSource = _queue.Items
            .Select(i => $"{i.Status,-11} {i.Link.Source}/{i.Link.Type} {i.LocalPath ?? i.Error ?? i.Link.OriginalUrl}")
            .ToArray();
    }

    private void Log(string message)
    {
        SetStatus(message);
        try
        {
            DataPaths.AppendLog(message);
        }
        catch
        {
            // El log nunca debe bloquear la GUI.
        }
    }

    private void SetStatus(string message) => _status.Text = message;
}
