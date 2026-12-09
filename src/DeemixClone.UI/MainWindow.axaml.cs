using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DeemixClone.Core;

namespace DeemixClone.UI;

/// <summary>
/// Ventana principal de DeemixClone (UI Avalonia multiplataforma, tema oscuro azul/morado).
/// Construida por código; la misma GUI se publica para Windows y macOS.
/// </summary>
public class MainWindow : Window
{
    private readonly DownloadQueue _queue = new();
    private readonly PeakingEqualizer _equalizer = new();

    private readonly TextBox _searchInput = new();
    private readonly ListBox _catalogList = new();
    private readonly TextBox _linkInput = new();
    private readonly ListBox _queueList = new();

    private readonly TextBox _tagPath = new();
    private readonly TextBox _tagTitle = new();
    private readonly TextBox _tagArtist = new();
    private readonly TextBox _tagAlbum = new();

    private readonly TextBlock[] _bandLabels = new TextBlock[3];

    private readonly Button[] _navButtons = new Button[5];
    private readonly Control[] _panels = new Control[5];
    private readonly TextBlock _sectionTitle = new() { Classes = { "title" } };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };

    private static readonly string[] SectionNames = ["Catálogo", "Descargas", "Etiquetas ID3v1", "Ecualizador", "Acerca de"];

    public MainWindow()
    {
        Title = "DeemixClone v1.2.0 — .NET 11";
        Width = 1100;
        Height = 680;
        MinWidth = 820;
        MinHeight = 520;

        var background = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse("#0B1026"), 0.0),
                new GradientStop(Color.Parse("#171238"), 0.4),
                new GradientStop(Color.Parse("#25145E"), 0.75),
                new GradientStop(Color.Parse("#0E2A5C"), 1.0),
            },
        };

        var root = new Border { Background = background };
        var layout = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("240,*"),
            Margin = new Thickness(16),
        };
        root.Child = layout;

        layout.Children.Add(BuildSidebar());
        layout.Children.Add(BuildContent());

        Content = root;

        _panels[0] = BuildCatalogPanel();
        _panels[1] = BuildDownloadsPanel();
        _panels[2] = BuildTagsPanel();
        _panels[3] = BuildEqualizerPanel();
        _panels[4] = BuildAboutPanel();

        var host = _contentHost!;
        for (var i = 0; i < _panels.Length; i++)
        {
            Grid.SetRow(_panels[i], 1);
            host.Children.Add(_panels[i]);
        }

        ShowPanel(0);
        RefreshCatalog();
        SetStatus("Listo.");
    }

    private Control BuildSidebar()
    {
        var header = new StackPanel { Spacing = 2, Margin = new Thickness(4, 4, 4, 20) };
        header.Children.Add(new TextBlock
        {
            Text = "DeemixClone",
            FontSize = 24,
            FontWeight = FontWeight.Bold,
            Foreground = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#00B4DB"), 0.0),
                    new GradientStop(Color.Parse("#9E93F5"), 1.0),
                },
            },
        });
        header.Children.Add(new TextBlock { Text = ".NET 11 · Avalonia UI", Classes = { "subtitle" } });

        var nav = new StackPanel { Spacing = 6 };
        for (var i = 0; i < SectionNames.Length; i++)
        {
            var index = i;
            var button = new Button { Content = SectionNames[index] };
            button.Classes.Add("nav");
            button.Click += (_, _) => ShowPanel(index);
            _navButtons[index] = button;
            nav.Children.Add(button);
        }

        var footer = new TextBlock
        {
            Text = "v1.2.0 · Zero-dependencies",
            Classes = { "subtitle" },
            Margin = new Thickness(4, 16, 4, 0),
            VerticalAlignment = VerticalAlignment.Bottom,
        };

        var sidebar = new DockPanel { Margin = new Thickness(0, 0, 16, 0) };
        DockPanel.SetDock(footer, Dock.Bottom);
        sidebar.Children.Add(footer);
        sidebar.Children.Add(header);
        sidebar.Children.Add(nav);
        return sidebar;
    }

    private Control BuildContent()
    {
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };

        _sectionTitle.Margin = new Thickness(0, 4, 0, 12);
        Grid.SetRow(_sectionTitle, 0);
        grid.Children.Add(_sectionTitle);

        var statusCard = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#14FFFFFF")),
            BorderBrush = new SolidColorBrush(Color.Parse("#2EFFFFFF")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12, 8),
            Margin = new Thickness(0, 12, 0, 0),
            Child = _status,
        };
        Grid.SetRow(statusCard, 2);
        grid.Children.Add(statusCard);

        // Reemplazado por el constructor: las tarjetas se insertan en la fila 1 del mismo Grid.
        var outer = new Border { Child = grid };
        _contentHost = grid;
        return outer;
    }

    private Grid? _contentHost;

    private void ShowPanel(int index)
    {
        for (var i = 0; i < _panels.Length; i++)
        {
            if (_panels[i] is not null)
            {
                _panels[i].IsVisible = i == index;
            }

            if (_navButtons[i] is not null)
            {
                if (i == index)
                {
                    _navButtons[i].Classes.Add("selected");
                }
                else
                {
                    _navButtons[i].Classes.Remove("selected");
                }
            }
        }

        _sectionTitle.Text = SectionNames[index];
    }

    private static Button AccentButton(string text)
    {
        var button = new Button { Content = text, HorizontalAlignment = HorizontalAlignment.Stretch };
        button.Classes.Add("accent");
        return button;
    }

    private static Border Card(Control child) => new()
    {
        Background = new SolidColorBrush(Color.Parse("#14FFFFFF")),
        BorderBrush = new SolidColorBrush(Color.Parse("#2EFFFFFF")),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(14),
        Padding = new Thickness(16),
        Child = child,
    };

    private Control BuildCatalogPanel()
    {
        _searchInput.Classes.Add("input");
        _searchInput.KeyUp += (_, _) => RefreshCatalog();

        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(new TextBlock { Text = "Búsqueda en el catálogo local", Classes = { "subtitle" } });
        panel.Children.Add(_searchInput);
        panel.Children.Add(Card(_catalogList));
        return panel;
    }

    private Control BuildDownloadsPanel()
    {
        _linkInput.Classes.Add("input");

        var addButton = AccentButton("＋ Agregar enlace");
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

        var processButton = AccentButton("▶ Procesar siguiente");
        processButton.Click += async (_, _) => await ProcessOneAsync();

        var processAllButton = AccentButton("⚡ Procesar todas (multihilo)");
        processAllButton.Click += async (_, _) => await ProcessAllAsync();

        var note = new TextBlock
        {
            Text = "Multihilo con límite de 4 descargas simultáneas. En esta versión se procesan archivos locales; la descarga remota permanece documentada como brecha funcional.",
            TextWrapping = TextWrapping.Wrap,
            Classes = { "subtitle" },
        };

        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(_linkInput);
        panel.Children.Add(addButton);
        panel.Children.Add(processButton);
        panel.Children.Add(processAllButton);
        panel.Children.Add(note);
        panel.Children.Add(Card(_queueList));
        return panel;
    }

    private Control BuildTagsPanel()
    {
        _tagPath.Classes.Add("input");
        _tagTitle.Classes.Add("input");
        _tagArtist.Classes.Add("input");
        _tagAlbum.Classes.Add("input");

        var browse = AccentButton("Seleccionar MP3…");
        browse.Click += async (_, _) => await PickMp3Async();

        var write = AccentButton("Escribir etiquetas ID3v1");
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

        var note = new TextBlock { Text = "Solo MP3/ID3v1. FLAC/Vorbis no implementado en esta versión.", Classes = { "subtitle" }, TextWrapping = TextWrapping.Wrap };

        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(_tagPath);
        panel.Children.Add(browse);
        panel.Children.Add(_tagTitle);
        panel.Children.Add(_tagArtist);
        panel.Children.Add(_tagAlbum);
        panel.Children.Add(write);
        panel.Children.Add(note);
        return Card(panel);
    }

    private Control BuildEqualizerPanel()
    {
        var names = new[] { "Graves · 80 Hz", "Medios · 400 Hz", "Agudos · 8000 Hz" };
        var panel = new StackPanel { Spacing = 14 };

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

            _bandLabels[band] = label;
            panel.Children.Add(label);
            panel.Children.Add(slider);
        }

        panel.Children.Add(new TextBlock
        {
            Text = "Ecualizador peaking de 3 bandas del Core (biquad). La reproducción de audio no está integrada en esta versión.",
            TextWrapping = TextWrapping.Wrap,
            Classes = { "subtitle" },
        });
        return Card(panel);
    }

    private Control BuildAboutPanel()
    {
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Text = "DeemixClone v1.2.0 — .NET 11 / Avalonia UI (Windows + macOS)\n\n"
                 + "Interfaz gráfica única multiplataforma con tema oscuro en paleta azul/morado. Distribuciones zero-dependency: binarios self-contained single-file con el runtime de .NET 11 embebido.\n\n"
                 + "Incluye: catálogo local con búsqueda, cola de descargas multihilo, editor de etiquetas ID3v1 y ecualizador peaking de 3 bandas.\n\n"
                 + "Brechas documentadas: descarga remota desde servicios de música, conversión FLAC/320 kbps, etiquetas Vorbis, reproducción MP3/FLAC, letras sincronizadas, gestión de cuentas, integración Gemini y vistas de álbumes/artistas/playlists.",
        });
        return Card(panel);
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
        _catalogList.ItemsSource = LocalCatalog.Search(_searchInput.Text)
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
