using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Track = DeemixClone.Core.Track;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DeemixClone.Core;

namespace DeemixClone.UI;

/// <summary>
/// Ventana principal de DeemixClone (UI Avalonia multiplataforma, tema oscuro azul/morado).
/// Construida por código; la misma GUI se publica para Windows y macOS.
/// Layout adaptable: sidebar fija razonable, paneles con Grid (listas en fila *) o ScrollViewer.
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

    // REPAIR (P5): los títulos se declaran antes que los arreglos indexados
    // por ellos, para dimensionarlos desde SectionNames.Length.
    private static readonly string[] SectionNames = ["Catálogo", "Descargas", "Etiquetas ID3v1", "Ecualizador", "Acerca de"];

    // REPAIR (P2): mnemonics de acceso por teclado (Alt+letra) para la sidebar.
    private static readonly string[] NavLabels = ["_Catálogo", "_Descargas", "_Etiquetas ID3v1", "Ec_ualizador", "_Acerca de"];

    private readonly Button[] _navButtons = new Button[SectionNames.Length];
    private readonly Control[] _panels = new Control[SectionNames.Length];
    private readonly TextBlock _sectionTitle = new() { Classes = { "title" } };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };

    private Button? _processButton;
    private Button? _processAllButton;
    private CancellationTokenSource? _processingCts;

    // REPAIR (B4/P6): la versión se lee del ensamblado (Directory.Build.props),
    // no está hardcodeada en tres sitios de la UI.
    private static string AppVersion =>
        typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "dev";

    private static string DotNetMajor => Environment.Version.Major.ToString();

    private Grid? _contentHost;

    public MainWindow()
    {
        Title = $"DeemixClone v{AppVersion} — .NET {DotNetMajor}";
        Width = 1100;
        Height = 680;
        MinWidth = 760;
        MinHeight = 500;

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
            ColumnDefinitions = new ColumnDefinitions("224,*"),
            Margin = new Thickness(20),
        };
        root.Child = layout;

        layout.Children.Add(BuildSidebar());
        layout.Children.Add(BuildContent());

        Content = root;

        Func<Control>[] builders =
        [
            BuildCatalogPanel,
            BuildDownloadsPanel,
            BuildTagsPanel,
            BuildEqualizerPanel,
            BuildAboutPanel,
        ];
        for (var i = 0; i < builders.Length; i++)
        {
            _panels[i] = builders[i]();
        }

        var host = _contentHost!;
        for (var i = 0; i < _panels.Length; i++)
        {
            Grid.SetRow(_panels[i], 1);
            host.Children.Add(_panels[i]);
        }

        // REPAIR (P3): anunciar los cambios de sección a lectores de pantalla.
        AutomationProperties.SetLiveSetting(_sectionTitle, AutomationLiveSetting.Polite);

        // REPAIR (P2): Ctrl+1..5 salta directo a cada sección.
        KeyDown += (_, e) =>
        {
            if (!e.KeyModifiers.HasFlag(KeyModifiers.Control)) return;
            var index = e.Key switch
            {
                Key.D1 => 0,
                Key.D2 => 1,
                Key.D3 => 2,
                Key.D4 => 3,
                Key.D5 => 4,
                _ => -1,
            };
            if (index >= 0) ShowPanel(index);
        };

        ShowPanel(0);
        RefreshCatalog();
        SetStatus("Listo.");

        // REPAIR (A4): cancelar cualquier procesamiento en curso al cerrar.
        Closed += (_, _) => _processingCts?.Cancel();
    }

    private Control BuildSidebar()
    {
        var header = new StackPanel { Spacing = 2, Margin = new Thickness(4, 4, 4, 24) };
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
        header.Children.Add(new TextBlock { Text = $".NET {DotNetMajor} · Avalonia UI", Classes = { "subtitle" } });

        var nav = new StackPanel { Spacing = 6 };
        for (var i = 0; i < SectionNames.Length; i++)
        {
            var index = i;
            // REPAIR (P2/P3): ToggleButton con mnemonic y estado marcado
            // semántico (IsChecked), no solo color.
            var button = new ToggleButton { Content = NavLabels[index], HorizontalAlignment = HorizontalAlignment.Stretch };
            button.Classes.Add("nav");
            button.Click += (_, _) => ShowPanel(index);
            _navButtons[index] = button;
            nav.Children.Add(button);
        }

        var footer = new TextBlock
        {
            Text = $"v{AppVersion} · Sin runtime que instalar",
            Classes = { "subtitle" },
            Margin = new Thickness(4, 16, 4, 0),
            VerticalAlignment = VerticalAlignment.Bottom,
        };

        var sidebar = new DockPanel { Margin = new Thickness(0, 0, 20, 0) };
        DockPanel.SetDock(footer, Dock.Bottom);
        sidebar.Children.Add(footer);
        sidebar.Children.Add(header);
        sidebar.Children.Add(nav);
        return sidebar;
    }

    private Control BuildContent()
    {
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };

        _sectionTitle.Margin = new Thickness(0, 2, 0, 16);
        Grid.SetRow(_sectionTitle, 0);
        grid.Children.Add(_sectionTitle);

        var statusCard = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#14FFFFFF")),
            BorderBrush = new SolidColorBrush(Color.Parse("#2EFFFFFF")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12, 10),
            Margin = new Thickness(0, 16, 0, 0),
            Child = _status,
        };
        Grid.SetRow(statusCard, 2);
        grid.Children.Add(statusCard);

        var outer = new Border { Child = grid };
        _contentHost = grid;
        return outer;
    }

    private void ShowPanel(int index)
    {
        // REPAIR (P4): índice inválido no debe dejar la UI en blanco.
        if ((uint)index >= (uint)SectionNames.Length) return;

        var focusWasOnNav = false;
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

                // REPAIR (P3): estado marcado semántico, no solo color.
                if (_navButtons[i] is ToggleButton toggle)
                {
                    toggle.IsChecked = i == index;
                }
            }
        }

        _sectionTitle.Text = SectionNames[index];

        // REPAIR (P2): si la activación fue por teclado (foco en la
        // sidebar), mover el foco al primer control enfocable del panel.
        try
        {
            var focused = FocusManager?.GetFocusedElement();
            focusWasOnNav = _navButtons.Any(b => b is not null && ReferenceEquals(b, focused));
        }
        catch
        {
            focusWasOnNav = false;
        }

        if (focusWasOnNav)
        {
            FocusFirstInPanel(_panels[index]);
        }
    }

    private static void FocusFirstInPanel(Control? root)
    {
        if (root is null) return;

        if (root is (Button or TextBox or ListBox or Slider) && root.IsVisible)
        {
            root.Focus();
            return;
        }

        if (root is Panel panel)
        {
            foreach (var child in panel.Children)
            {
                FocusFirstInPanel(child);
            }
        }
        else if (root is ContentControl content && content.Content is Control childControl)
        {
            FocusFirstInPanel(childControl);
        }
        else if (root is ScrollViewer scrollViewer && scrollViewer.Content is Control scrolled)
        {
            FocusFirstInPanel(scrolled);
        }
    }

    private static Button AccentButton(string text)
    {
        var button = new Button { Content = text, HorizontalAlignment = HorizontalAlignment.Stretch };
        button.Classes.Add("accent");
        return button;
    }

    private static TextBlock Label(string text) => new() { Text = text, Classes = { "subtitle" } };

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

        var panel = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,Auto,*"),
            RowSpacing = 12,
        };
        panel.Children.Add(Label("Búsqueda en el catálogo local"));
        Grid.SetRow(_searchInput, 1);
        panel.Children.Add(_searchInput);
        var listCard = Card(_catalogList);
        Grid.SetRow(listCard, 2);
        panel.Children.Add(listCard);
        return panel;
    }

    private Control BuildDownloadsPanel()
    {
        _linkInput.Classes.Add("input");

        var addButton = AccentButton("Agregar enlace");
        addButton.Click += (_, _) =>
        {
            // REPAIR (B4): no encolar entradas vacías; avisar duplicados.
            if (string.IsNullOrWhiteSpace(_linkInput.Text))
            {
                SetStatus("Pega un enlace o una ruta de archivo local primero.");
                return;
            }

            var parsed = LinkParser.Parse(_linkInput.Text);
            var alreadyQueued = _queue.Items.Any(i =>
                i.Link.OriginalUrl == parsed.OriginalUrl &&
                (i.Status == DownloadStatus.Queued || i.Status == DownloadStatus.Downloading));
            if (alreadyQueued)
            {
                SetStatus("Ese enlace ya está en la cola.");
                return;
            }

            _queue.Enqueue(parsed);
            RefreshQueue();
            _linkInput.Text = string.Empty;
            Log($"Enlace agregado: {parsed.Source}/{parsed.Type}");
            if (parsed.Source == LinkSource.Unknown)
            {
                SetStatus("El enlace no fue reconocido; se agregó como desconocido.");
            }
        };

        var processButton = AccentButton("Procesar siguiente");
        processButton.Click += async (_, _) => await ProcessOneAsync();
        _processButton = processButton;

        var processAllButton = AccentButton("Procesar todas (multihilo)");
        processAllButton.Click += async (_, _) => await ProcessAllAsync();
        _processAllButton = processAllButton;

        var note = new TextBlock
        {
            Text = "Multihilo con límite de 4 descargas simultáneas. En esta versión se procesan archivos locales; la descarga remota permanece documentada como brecha funcional.",
            TextWrapping = TextWrapping.Wrap,
            Classes = { "subtitle" },
        };

        var panel = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto,Auto,Auto"),
            RowSpacing = 12,
        };
        panel.Children.Add(Label("Enlace o ruta de archivo local"));
        Grid.SetRow(_linkInput, 1);
        panel.Children.Add(_linkInput);
        Grid.SetRow(addButton, 2);
        panel.Children.Add(addButton);
        Grid.SetRow(processButton, 3);
        panel.Children.Add(processButton);
        Grid.SetRow(processAllButton, 4);
        panel.Children.Add(processAllButton);
        Grid.SetRow(note, 5);
        panel.Children.Add(note);
        var listCard = Card(_queueList);
        // REPAIR (P7): lista con altura mínima útil también en ventanas bajas;
        // el panel completo vive en un ScrollViewer.
        listCard.MinHeight = 140;
        _queueList.MaxHeight = 260;
        Grid.SetRow(listCard, 6);
        panel.Children.Add(listCard);
        return new ScrollViewer { Content = panel };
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
        write.Click += async (_, _) =>
        {
            try
            {
                var track = new Track("manual", _tagTitle.Text ?? string.Empty, _tagArtist.Text ?? string.Empty, _tagAlbum.Text ?? string.Empty, 0, string.Empty);
                var path = _tagPath.Text ?? string.Empty;
                // REPAIR (B4): la escritura no bloquea el hilo de UI.
                await Task.Run(() => MetadataTagger.WriteId3v1(path, track));
                Log("Etiquetas ID3v1 escritas correctamente.");
            }
            catch (Exception ex)
            {
                SetStatus($"Error al etiquetar: {ex.Message}");
            }
        };

        var note = new TextBlock { Text = "Solo MP3/ID3v1. FLAC/Vorbis no implementado en esta versión.", Classes = { "subtitle" }, TextWrapping = TextWrapping.Wrap };

        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(Label("Archivo MP3"));
        panel.Children.Add(_tagPath);
        panel.Children.Add(browse);
        panel.Children.Add(Label("Título"));
        panel.Children.Add(_tagTitle);
        panel.Children.Add(Label("Artista"));
        panel.Children.Add(_tagArtist);
        panel.Children.Add(Label("Álbum"));
        panel.Children.Add(_tagAlbum);
        panel.Children.Add(write);
        panel.Children.Add(note);
        return new ScrollViewer { Content = Card(panel) };
    }

    private Control BuildEqualizerPanel()
    {
        var names = new[] { "Graves · 80 Hz", "Medios · 400 Hz", "Agudos · 8000 Hz" };
        var panel = new StackPanel { Spacing = 16 };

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
        return new ScrollViewer { Content = Card(panel) };
    }

    private Control BuildAboutPanel()
    {
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Text = $"DeemixClone v{AppVersion} — .NET {DotNetMajor} / Avalonia UI (Windows + macOS)\n\n"
                 + "Interfaz gráfica única multiplataforma con tema oscuro en paleta azul/morado y layout adaptable (sidebar + paneles con scroll). Distribuciones zero-dependency: binarios self-contained single-file con el runtime de .NET 11 embebido.\n\n"
                 + "Incluye: catálogo local con búsqueda, cola de descargas multihilo, editor de etiquetas ID3v1 y ecualizador peaking de 3 bandas.\n\n"
                 + "Brechas documentadas: descarga remota desde servicios de música, conversión FLAC/320 kbps, etiquetas Vorbis, reproducción MP3/FLAC, letras sincronizadas, gestión de cuentas, integración Gemini y vistas de álbumes/artistas/playlists.",
        });
        return new ScrollViewer { Content = Card(panel) };
    }

    private void SetProcessingButtonsEnabled(bool enabled)
    {
        // REPAIR (A1/A2/B4): sin esto, un doble click lanzaba procesamientos
        // concurrentes sobre la misma cola.
        if (_processButton is not null) _processButton.IsEnabled = enabled;
        if (_processAllButton is not null) _processAllButton.IsEnabled = enabled;
    }

    private async Task ProcessOneAsync()
    {
        SetProcessingButtonsEnabled(false);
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
        finally
        {
            SetProcessingButtonsEnabled(true);
        }
    }

    private async Task ProcessAllAsync()
    {
        SetProcessingButtonsEnabled(false);
        _processingCts?.Cancel();
        _processingCts = new CancellationTokenSource();
        var token = _processingCts.Token;
        try
        {
            SetStatus("Procesando descargas en paralelo (máx. 4 hilos)…");
            // REPAIR (A4): copia asíncrona real con el token (sin Task.Run
            // envolviendo la copia síncrona, que no era cancelable).
            var results = await _queue.ProcessAsync(
                link => LocalFileDownloader.DownloadAsync(link, DataPaths.DownloadsDirectory, token),
                maxDegreeOfParallelism: 4,
                cancellationToken: token);
            RefreshQueue();
            var failures = results.Count(r => r.Status == DownloadStatus.Failed);
            Log(failures == 0
                ? $"Procesadas {results.Count} descarga(s) sin errores."
                : $"Procesadas {results.Count} descarga(s); {failures} con error. Revisa el detalle en la sección «Descargas».");
        }
        catch (OperationCanceledException)
        {
            RefreshQueue();
            SetStatus("Procesamiento cancelado; los elementos no iniciados volvieron a la cola.");
        }
        catch (InvalidOperationException ex)
        {
            SetStatus(ex.Message);
        }
        catch (Exception ex)
        {
            SetStatus($"Error de descarga: {ex.Message}");
        }
        finally
        {
            SetProcessingButtonsEnabled(true);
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
            .Select(i =>
            {
                var detail = i.LocalPath is not null
                    ? Path.GetFileName(i.LocalPath)
                    : i.Error ?? i.Link.OriginalUrl;
                return $"{i.Status,-11} {i.Link.Source}/{i.Link.Type}  {detail}";
            })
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
