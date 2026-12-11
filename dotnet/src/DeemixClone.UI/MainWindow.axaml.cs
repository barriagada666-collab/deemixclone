using System.Net.NetworkInformation;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using DeemixClone.Core;

namespace DeemixClone.UI;

/// <summary>Paleta equivalente a las variables CSS del webui de Electron.</summary>
public sealed record Palette(
    IBrush MainBackground,
    IBrush PanelsBackground,
    IBrush SecondaryBackground,
    IBrush Foreground,
    IBrush Primary,
    IBrush TableHighlight,
    IBrush Muted
);

/// <summary>
/// Réplica en Avalonia del GUI de Electron (deemix-gui):
/// sidebar de navegación con 7 secciones y selector de tema, buscador superior,
/// barra lateral derecha de descargas y páginas equivalentes.
/// </summary>
public partial class MainWindow : Window
{
    // Mismos colores que webui/src/styles/css/base.css (dark / light / purple).
    private static readonly Dictionary<string, Palette> Palettes = new()
    {
        ["dark"] = new Palette(
            Brushes(" #121216"), Brushes("#1A1A23"), Brushes("#24242E"),
            Brushes("#EDEDED"), Brushes("#0A85FF"), Brushes("#32323E"), Brushes("#9A9AA8")),
        ["light"] = new Palette(
            Brushes("#FFFFFF"), Brushes("#C5C6C9"), Brushes("#EDEDED"),
            Brushes("#333333"), Brushes("#0A85FF"), Brushes("#D6D6D6"), Brushes("#5A5A5A")),
        ["purple"] = new Palette(
            Brushes("#0C041B"), Brushes("#100727"), Brushes("#130A29"),
            Brushes("#EDEDED"), Brushes("#0A85FF"), Brushes("#311772"), Brushes("#8F84B8"))
    };

    private static SolidColorBrush Brushes(string hex) => new(Color.Parse(hex.Trim()));


    // (icono, etiqueta, mnemonic) en el mismo orden que la sidebar de Electron.
    private static readonly (string Icon, string Label, string Mnemonic)[] Sections =
    [
        ("home", "Inicio", "Inicio"),
        ("search", "Buscar", "Buscar"),
        ("show_chart", "Charts", "Charts"),
        ("star", "Favoritos", "Favoritos"),
        ("link", "Analizar Enlaces", "Analizar"),
        ("settings", "Ajustes", "Ajustes"),
        ("info", "Acerca De", "Acerca")
    ];

    private static readonly string[] Themes = ["dark", "light", "purple"];

    private readonly DownloadQueue _queue = new();
    private readonly PeakingEqualizer _equalizer = new();

    // Shell
    private readonly List<Action<Palette>> _themeTargets = [];
    private readonly ToggleButton[] _navButtons = new ToggleButton[Sections.Length];
    private readonly Path[] _navIcons = new Path[Sections.Length];
    private readonly TextBlock[] _navLabels = new TextBlock[Sections.Length];
    private readonly List<(Button Button, string Theme)> _themeButtons = [];
    private readonly Control[] _pages = new Control[Sections.Length];
    private readonly List<int> _history = [];
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
    private readonly TextBlock _logo = new() { FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center };

    private Border _sidebar = null!;
    private Border _downloadBar = null!;
    private StackPanel _downloadBarBody = null!;
    private StackPanel _downloadBarCollapsed = null!;
    private Button _downloadToggle = null!;
    private ScrollViewer _pageScroll = null!;
    private Grid _pageHost = null!;
    private Palette _palette = Palettes["dark"];
    private string _themeName = "dark";
    private int _currentIndex;
    private int _historyIndex = -1;
    private bool _slimSidebar;
    private bool _downloadBarExpanded = true;

    // Buscador superior
    private readonly TextBox _searchInput = new();

    // Página Buscar
    private readonly TextBox _catalogSearch = new();
    private readonly StackPanel _searchResultsHost = new() { Spacing = 8 };
    private readonly List<(Button Button, string Tab)> _searchTabButtons = [];
    private string _searchTerm = "";
    private string _searchTab = "all";

    // Página Favoritos
    private readonly StackPanel _favoritesHost = new() { Spacing = 8 };
    private readonly List<(Button Button, string Tab)> _favoritesTabButtons = [];
    private string _favoritesTab = "playlist";

    // Página Analizar Enlaces
    private readonly StackPanel _analyzerHost = new() { Spacing = 12 };

    // Barra de descargas (derecha)
    private readonly TextBox _linkInput = new();
    private readonly StackPanel _queueItemsHost = new() { Spacing = 10 };
    private readonly TextBlock _queueCountLabel = new() { FontSize = 12, Margin = new Thickness(0, 0, 0, 6) };
    private Button? _processButton;
    private Button? _processAllButton;
    private CancellationTokenSource? _processingCts;
    private string _downloadDirectory = DataPaths.DownloadsDirectory;

    // Página Ajustes
    private readonly TextBox _downloadDirInput = new();
    private readonly TextBox _arlInput = new();
    private readonly NumericUpDown _concurrencyInput = new() { Minimum = 1, Maximum = 16, Value = 4, Increment = 1 };
    private readonly CheckBox _slimCheckbox = new() { Content = "Barra lateral delgada" };

    // Etiquetas ID3v1
    private readonly TextBox _tagPath = new();
    private readonly TextBox _tagTitle = new();
    private readonly TextBox _tagArtist = new();
    private readonly TextBox _tagAlbum = new();

    // Ecualizador
    private readonly TextBlock[] _bandLabels = new TextBlock[3];

    private static string AppVersion => typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "dev";
    private static string DotNetMajor => Environment.Version.Major.ToString();

    public MainWindow()
    {
        Title = $"DeemixClone {AppVersion}";
        Width = 1100;
        Height = 680;
        MinWidth = 760;
        MinHeight = 500;

        var root = new Border();
        Themed(root, (c, p) => c.Background = p.MainBackground);

        var layout = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };

        _sidebar = BuildSidebar();
        layout.Children.Add(_sidebar);

        var content = BuildContent();
        Grid.SetColumn(content, 1);
        layout.Children.Add(content);

        _downloadBar = BuildDownloadBar();
        Grid.SetColumn(_downloadBar, 2);
        layout.Children.Add(_downloadBar);

        root.Child = layout;
        Content = root;

        _pages[0] = BuildHomePage();
        _pages[1] = BuildSearchPage();
        _pages[2] = BuildChartsPage();
        _pages[3] = BuildFavoritesPage();
        _pages[4] = BuildAnalyzerPage();
        _pages[5] = BuildSettingsPage();
        _pages[6] = BuildAboutPage();

        for (var i = 0; i < _pages.Length; i++)
        {
            _pages[i].IsVisible = false;
            _pageHost.Children.Add(_pages[i]);
        }

        KeyDown += OnKeyDown;
        Closed += (_, _) => _processingCts?.Cancel();

        ApplyTheme("dark");
        ShowPanel(0, recordHistory: true);
        RefreshQueue();
        SetStatus("Listo.");
    }

    // ---------------------------------------------------------------- helpers

    private T Themed<T>(T control, Action<T, Palette> apply) where T : Control
    {
        _themeTargets.Add(p => apply(control, p));
        return control;
    }

    private TextBlock Ink(TextBlock text, Func<Palette, IBrush>? pick = null) =>
        Themed(text, (c, p) => c.Foreground = (pick ?? (x => x.Foreground))(p));

    private Border Bg(Border border, Func<Palette, IBrush> pick) => Themed(border, (c, p) => c.Background = pick(p));

    private T BorderInk<T>(T control, Func<Palette, IBrush> pick) where T : TemplatedControl =>
        Themed(control, (c, p) => c.BorderBrush = pick(p));

    private Border BorderInk(Border border, Func<Palette, IBrush> pick) =>
        Themed(border, (c, p) => c.BorderBrush = pick(p));

    private T InkControl<T>(T control, Func<Palette, IBrush> pick) where T : TemplatedControl =>
        Themed(control, (c, p) => c.Foreground = pick(p));

    private static Path Glyph(string name, double size = 24) => new()
    {
        Data = StreamGeometry.Parse(Icons.Paths.TryGetValue(name, out var data) ? data : Icons.Paths["info"]),
        Stretch = Stretch.Uniform,
        Width = size,
        Height = size,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };

    /// <summary>Colorea un icono vectorial (Path.Fill) según el tema.</summary>
    private Path IconInk(Path path, Func<Palette, IBrush>? pick = null) =>
        Themed(path, (c, p) => c.Fill = (pick ?? (x => x.Foreground))(p));

    private static TextBlock H1(string text) => new() { Text = text, Classes = { "h1" } };

    private static TextBlock H2(string text) => new() { Text = text, Classes = { "h2" } };

    private static TextBlock H3(string text) => new() { Text = text, Classes = { "h3" } };

    private static TextBlock Muted(string text) => new() { Text = text, Classes = { "subtitle" } };

    private static string MmSs(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

    private Button AccentButton(string text)
    {
        var button = new Button { Content = text, Classes = { "accent" } };
        Themed(button, (c, p) =>
        {
            c.Background = p.Primary;
            c.Foreground = Brushes("#FFFFFF");
        });
        return button;
    }

    private Button FlatIconButton(string glyph, string tooltip, Action onClick, double size = 22)
    {
        var icon = Glyph(glyph, size);
        IconInk(icon);
        var button = new Button
        {
            Content = icon,
            Background = Brushes("#00000000"),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(4),
            Margin = new Thickness(2)
        };
        ToolTip.SetTip(button, tooltip);
        AutomationProperties.SetName(button, tooltip);
        button.Click += (_, _) => onClick();
        return button;
    }

    private Border Card(Control child)
    {
        var border = new Border { Child = child, Classes = { "card" } };
        Bg(border, p => p.SecondaryBackground);
        BorderInk(border, p => p.TableHighlight);
        return border;
    }

    // ---------------------------------------------------------------- sidebar

    private Border BuildSidebar()
    {
        var stack = new StackPanel { Spacing = 0 };

        _logo.Text = "deemix";
        _logo.FontSize = 30;
        _logo.Margin = new Thickness(12, 20, 12, 24);
        _logo.Foreground = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse("#00B4DB"), 0),
                new GradientStop(Color.Parse("#9E93F5"), 1)
            }
        };
        stack.Children.Add(_logo);

        for (var i = 0; i < Sections.Length; i++)
        {
            var index = i;
            var icon = Glyph(Sections[i].Icon, 26);
            var label = new TextBlock
            {
                Text = Sections[i].Label,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 15
            };
            _navIcons[i] = icon;
            _navLabels[i] = label;

            var button = new ToggleButton
            {
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 12,
                    Children = { icon, label }
                },
                Height = 64,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(16, 0),
                CornerRadius = new CornerRadius(0),
                BorderThickness = new Thickness(0),
                Background = Brushes("#00000000")
            };
            AutomationProperties.SetName(button, Sections[i].Label);
            button.Click += (_, _) => ShowPanel(index, recordHistory: true);
            _navButtons[i] = button;

            Themed(button, (c, p) =>
            {
                c.Background = _currentIndex == index ? p.MainBackground : Brushes("#00000000");
                c.Foreground = p.Foreground;
            });
            Themed(icon, (c, p) => c.Fill = _currentIndex == index ? p.Primary : p.Foreground);
            Ink(label);

            stack.Children.Add(button);
        }

        // Selector de tema (equivalente a #theme_selector del Electron).
        var themeRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Margin = new Thickness(16, 20, 16, 0)
        };
        var brush = Glyph("brush", 24);
        IconInk(brush);
        themeRow.Children.Add(brush);

        var togglers = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, VerticalAlignment = VerticalAlignment.Center };
        foreach (var theme in Themes)
        {
            var color = theme switch
            {
                "light" => "#FFFFFF",
                "purple" => "#460EAF",
                _ => "#141414"
            };
            var button = new Button
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(12),
                Background = Brushes(color),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(0)
            };
            ToolTip.SetTip(button, theme);
            AutomationProperties.SetName(button, $"Tema {theme}");
            BorderInk(button, p => p.TableHighlight);
            button.Click += (_, _) => ApplyTheme(theme);
            _themeButtons.Add((button, theme));
            togglers.Children.Add(button);
        }
        themeRow.Children.Add(togglers);
        stack.Children.Add(themeRow);

        var sidebar = new Border
        {
            Child = new ScrollViewer { Content = stack },
            Width = 224
        };
        Bg(sidebar, p => p.PanelsBackground);
        return sidebar;
    }

    private void ApplyTheme(string name)
    {
        if (!Palettes.TryGetValue(name, out var palette)) return;
        _themeName = name;
        _palette = palette;

        if (Application.Current is { } app)
        {
            app.RequestedThemeVariant = name == "light" ? ThemeVariant.Light : ThemeVariant.Dark;
        }

        foreach (var apply in _themeTargets) apply(palette);
        foreach (var (button, theme) in _themeButtons)
        {
            button.BorderThickness = theme == name ? new Thickness(3) : new Thickness(1);
        }
    }

    private void ApplySlimSidebar(bool slim)
    {
        _slimSidebar = slim;
        _sidebar.Width = slim ? 64 : 224;
        _logo.FontSize = slim ? 15 : 30;
        for (var i = 0; i < _navLabels.Length; i++)
        {
            _navLabels[i].IsVisible = !slim;
            _navButtons[i].Padding = slim ? new Thickness(18, 0) : new Thickness(16, 0);
        }
        _slimCheckbox.IsChecked = slim;
    }

    // ------------------------------------------------------------- search bar

    private Control BuildSearchBar()
    {
        var icon = Glyph("search", 24);
        IconInk(icon);

        _searchInput.PlaceholderText = "Buscar o pega un enlace…";
        _searchInput.BorderThickness = new Thickness(0);
        _searchInput.Background = Brushes("#00000000");
        _searchInput.FontSize = 17;
        _searchInput.VerticalContentAlignment = VerticalAlignment.Center;
        InkControl(_searchInput, p => p.Foreground);
        _searchInput.KeyUp += (_, e) =>
        {
            if (e.Key == Key.Enter) OnGlobalSearch();
        };

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        grid.Children.Add(icon);
        Grid.SetColumn(_searchInput, 1);
        grid.Children.Add(_searchInput);

        var bar = new Border
        {
            Child = grid,
            Height = 45,
            CornerRadius = new CornerRadius(15),
            Padding = new Thickness(16, 0),
            Margin = new Thickness(0, 10, 0, 20)
        };
        Bg(bar, p => p.SecondaryBackground);
        return bar;
    }

    private void OnGlobalSearch()
    {
        var term = _searchInput.Text?.Trim() ?? "";
        if (term.Length == 0) return;

        if (_currentIndex == 4)
        {
            AnalyzeLink(term);
            return;
        }

        _searchTerm = term;
        _catalogSearch.Text = term;
        ShowPanel(1, recordHistory: true);
        RenderSearchResults();
    }

    // ----------------------------------------------------------------- layout

    private Control BuildContent()
    {
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(10, 0, 10, 0) };

        var searchBar = BuildSearchBar();
        grid.Children.Add(searchBar);

        _pageHost = new Grid();
        _pageScroll = new ScrollViewer { Content = _pageHost, Padding = new Thickness(0, 0, 10, 16) };
        Grid.SetRow(_pageScroll, 1);
        grid.Children.Add(_pageScroll);

        _status.Margin = new Thickness(2, 6, 2, 6);
        Ink(_status, p => p.Muted);
        Grid.SetRow(_status, 2);
        grid.Children.Add(_status);

        return grid;
    }

    private void ShowPanel(int index, bool recordHistory)
    {
        if ((uint)index >= (uint)_pages.Length || _pages[index] is null) return;

        _currentIndex = index;
        for (var i = 0; i < _pages.Length; i++)
        {
            if (_pages[i] is not null) _pages[i].IsVisible = i == index;
            _navButtons[i].IsChecked = i == index;
        }

        foreach (var apply in _themeTargets) apply(_palette);
        _pageScroll.Offset = new Vector(0, 0);

        if (recordHistory)
        {
            if (_historyIndex < _history.Count - 1)
            {
                _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);
            }
            if (_history.Count == 0 || _history[^1] != index)
            {
                _history.Add(index);
            }
            _historyIndex = _history.Count - 1;
        }
    }

    private void NavigateHistory(int delta)
    {
        var next = _historyIndex + delta;
        if (next < 0 || next >= _history.Count) return;
        _historyIndex = next;
        ShowPanel(_history[next], recordHistory: false);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            if (e.Key == Key.F)
            {
                _searchInput.Focus();
                e.Handled = true;
            }
            else if (e.Key == Key.B)
            {
                ToggleDownloadBar();
                e.Handled = true;
            }
            else if (e.Key is >= Key.D1 and <= Key.D7)
            {
                ShowPanel((int)(e.Key - Key.D1), recordHistory: true);
                e.Handled = true;
            }
        }
        else if (e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            if (e.Key == Key.Left) NavigateHistory(-1);
            if (e.Key == Key.Right) NavigateHistory(1);
        }
    }

    private void SetStatus(string message) => _status.Text = message;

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

    // ---------------------------------------------------------- download bar

    private Border BuildDownloadBar()
    {
        // Contenido expandido.
        _downloadBarBody = new StackPanel { Spacing = 10 };

        var iconsRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 2
        };
        iconsRow.Children.Add(FlatIconButton("folder_open", "Abrir carpeta de descargas", OpenDownloadsFolder));
        iconsRow.Children.Add(FlatIconButton("clear_all", "Limpiar descargas terminadas", OnCleanQueue));
        iconsRow.Children.Add(FlatIconButton("delete_sweep", "Cancelar todas las descargas", OnCancelQueue));
        _downloadBarBody.Children.Add(iconsRow);

        _linkInput.PlaceholderText = "Enlace de Deezer/Spotify o ruta local";
        _linkInput.Classes.Add("input");
        _linkInput.KeyUp += (_, e) =>
        {
            if (e.Key == Key.Enter) AddLinkToQueue();
        };
        InkControl(_linkInput, p => p.Foreground);
        Themed(_linkInput, (c, p) => c.Background = p.SecondaryBackground);
        _downloadBarBody.Children.Add(_linkInput);

        var addButton = AccentButton("Agregar enlace");
        addButton.Click += (_, _) => AddLinkToQueue();
        _downloadBarBody.Children.Add(addButton);

        _downloadBarBody.Children.Add(_queueCountLabel);
        Ink(_queueCountLabel, p => p.Muted);
        _downloadBarBody.Children.Add(new ScrollViewer { Content = _queueItemsHost, Height = 320 });

        var processRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        _processButton = AccentButton("Procesar siguiente");
        _processButton.Margin = new Thickness(0, 0, 4, 0);
        _processButton.Click += async (_, _) => await ProcessOneAsync();
        _processAllButton = AccentButton("Procesar todas");
        _processAllButton.Margin = new Thickness(4, 0, 0, 0);
        _processAllButton.Click += async (_, _) => await ProcessAllAsync();
        processRow.Children.Add(_processButton);
        Grid.SetColumn(_processAllButton, 1);
        processRow.Children.Add(_processAllButton);
        _downloadBarBody.Children.Add(processRow);

        // Contenido colapsado (equivalente a tab-hidden del Electron).
        _downloadBarCollapsed = new StackPanel
        {
            IsVisible = false,
            Spacing = 10,
            VerticalAlignment = VerticalAlignment.Top
        };
        var rotated = new TextBlock
        {
            Text = "descargas",
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        Ink(rotated);
        _downloadBarCollapsed.Children.Add(new LayoutTransformControl
        {
            LayoutTransform = new RotateTransform(90),
            Child = rotated,
            Margin = new Thickness(0, 12, 0, 0)
        });

        // Cabecera con el botón de plegado y asa de redimensionado.
        _downloadToggle = new Button
        {
            Content = Glyph("chevron_right", 24),
            Background = Brushes("#00000000"),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(6),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        InkControl(_downloadToggle, p => p.Foreground);
        _downloadToggle.Click += (_, _) => ToggleDownloadBar();

        var header = new DockPanel { LastChildFill = false };
        header.Children.Add(_downloadToggle);

        var body = new DockPanel { Margin = new Thickness(8, 0, 8, 10) };
        DockPanel.SetDock(header, Dock.Top);
        body.Children.Add(header);
        body.Children.Add(new ScrollViewer { Content = _downloadBarBody, Margin = new Thickness(0, 0, 0, 0) });
        body.Children.Add(_downloadBarCollapsed);

        var panel = new Border
        {
            Child = body,
            Width = 300
        };
        Bg(panel, p => p.PanelsBackground);
        return panel;
    }

    private void ToggleDownloadBar()
    {
        _downloadBarExpanded = !_downloadBarExpanded;
        _downloadBar.Width = _downloadBarExpanded ? 300 : 40;
        _downloadBarBody.IsVisible = _downloadBarExpanded;
        _downloadBarCollapsed.IsVisible = !_downloadBarExpanded;
        if (_downloadToggle.Content is Path icon)
        {
            icon.Data = StreamGeometry.Parse(_downloadBarExpanded ? Icons.Paths["chevron_right"] : Icons.Paths["chevron_left"]);
        }
    }

    private void AddLinkToQueue()
    {
        var text = _linkInput.Text?.Trim() ?? "";
        if (text.Length == 0)
        {
            SetStatus("Pega un enlace o una ruta de archivo local primero.");
            return;
        }

        var parsed = LinkParser.Parse(text);
        var alreadyQueued = _queue.Items.Any(i =>
            i.Link.OriginalUrl == parsed.OriginalUrl &&
            (i.Status == DownloadStatus.Queued || i.Status == DownloadStatus.Downloading));
        if (alreadyQueued)
        {
            SetStatus("Ese enlace ya está en la cola.");
            return;
        }

        _queue.Enqueue(parsed);
        _linkInput.Text = string.Empty;
        RefreshQueue();
        Log($"Enlace agregado: {parsed.Source}/{parsed.Type}");
        if (parsed.Source == LinkSource.Unknown)
        {
            SetStatus("El enlace no fue reconocido; se agregó como desconocido.");
        }
    }
}
