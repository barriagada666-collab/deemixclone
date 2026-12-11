using System.Net.NetworkInformation;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DeemixClone.Core;
using Track = DeemixClone.Core.Track;

namespace DeemixClone.UI;

// Páginas y lógica de la réplica Avalonia del GUI de Electron.
public partial class MainWindow
{
    private string? _analyzerRaw;
    private ParsedLink? _analyzerResult;

    // ------------------------------------------------------------ componentes

    private Border CoverPlaceholder(string glyph, double size = 56, double box = 156)
    {
        var icon = Glyph(glyph, size);
        icon.Fill = Brushes("#FFFFFF");
        return new Border
        {
            Width = box,
            Height = box,
            CornerRadius = new CornerRadius(8),
            Child = icon,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#6C5CE7"), 0),
                    new GradientStop(Color.Parse("#00B4DB"), 1)
                }
            }
        };
    }

    private Control ReleaseCard(string title, string subtitle, string glyph)
    {
        var stack = new StackPanel { Spacing = 6, Width = 156 };
        stack.Children.Add(CoverPlaceholder(glyph, 52, 156));
        var titleBlock = new TextBlock
        {
            Text = title,
            FontWeight = FontWeight.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 156
        };
        Ink(titleBlock);
        stack.Children.Add(titleBlock);
        var sub = new TextBlock { Text = subtitle, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 156 };
        sub.Classes.Add("subtitle");
        Ink(sub);
        stack.Children.Add(sub);

        var button = new Button
        {
            Content = stack,
            Background = Brushes("#00000000"),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Left
        };
        button.Click += (_, _) =>
        {
            _searchTerm = title;
            _catalogSearch.Text = title;
            ShowPanel(1, recordHistory: true);
            RenderSearchResults();
        };
        return button;
    }

    private Control TrackTable(IReadOnlyList<Track> tracks)
    {
        var stack = new StackPanel { Spacing = 0 };
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("3*,2*,2*,Auto,Auto") };
        foreach (var (text, column) in new[] { ("Título", 0), ("Artista", 1), ("Álbum", 2), ("Duración", 3), ("", 4) })
        {
            var cell = new TextBlock { Text = text, FontSize = 12, Opacity = 0.7 };
            cell.Classes.Add("subtitle");
            Grid.SetColumn(cell, column);
            header.Children.Add(cell);
        }
        stack.Children.Add(new Border
        {
            Child = header,
            Padding = new Thickness(8, 6),
            BorderThickness = new Thickness(0, 0, 0, 1)
        });

        foreach (var track in tracks)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("3*,2*,2*,Auto,Auto") };

            var title = new TextBlock { Text = track.Title, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            Ink(title);
            Grid.SetColumn(title, 0);
            row.Children.Add(title);

            var artist = new TextBlock { Text = track.Artist, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            artist.Classes.Add("secondary");
            Ink(artist);
            Grid.SetColumn(artist, 1);
            row.Children.Add(artist);

            var album = new TextBlock { Text = track.Album, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            album.Classes.Add("secondary");
            Ink(album);
            Grid.SetColumn(album, 2);
            row.Children.Add(album);

            var duration = new TextBlock { Text = MmSs(track.DurationSeconds), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0) };
            duration.Classes.Add("secondary");
            Ink(duration);
            Grid.SetColumn(duration, 3);
            row.Children.Add(duration);

            var download = FlatIconButton("get_app", "Descargar", () => EnqueueTrack(track));
            Grid.SetColumn(download, 4);
            row.Children.Add(download);

            stack.Children.Add(new Border { Child = row, Padding = new Thickness(8, 4) });
        }
        return stack;
    }

    private void EnqueueTrack(Track track)
    {
        var parsed = LinkParser.Parse(track.SourceUrl);
        _queue.Enqueue(parsed);
        RefreshQueue();
        if (!_downloadBarExpanded) ToggleDownloadBar();
        Log($"Encolado: {track.Artist} - {track.Title}");
    }

    private static IEnumerable<IGrouping<string, Track>> ByArtist() =>
        LocalCatalog.Tracks.GroupBy(t => t.Artist);

    private static IEnumerable<IGrouping<string, Track>> ByAlbum() =>
        LocalCatalog.Tracks.GroupBy(t => t.Album);

    // ------------------------------------------------------------------ Home

    private Control BuildHomePage()
    {
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(H1("Bienvenido"));

        var loginNote = new StackPanel { Spacing = 8 };
        loginNote.Children.Add(new TextBlock { Text = "Necesitas iniciar sesión para usar deemix. Puedes hacerlo desde Ajustes.", TextWrapping = TextWrapping.Wrap });
        var openSettings = AccentButton("Abrir ajustes");
        openSettings.HorizontalAlignment = HorizontalAlignment.Left;
        openSettings.Click += (_, _) => ShowPanel(5, recordHistory: true);
        loginNote.Children.Add(openSettings);
        var loginCard = Card(loginNote);

        stack.Children.Add(new Border
        {
            Child = loginCard,
            Margin = new Thickness(0, 12, 0, 4),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 16, 0, 0)
        });

        stack.Children.Add(H2("Playlists populares"));
        var playlistWrap = new WrapPanel { ItemWidth = 168, ItemHeight = 220 };
        foreach (var group in ByArtist())
        {
            playlistWrap.Children.Add(ReleaseCard(group.Key, $"{group.Count()} pistas", "queue_music"));
        }
        stack.Children.Add(playlistWrap);

        stack.Children.Add(H2("Álbumes más escuchados"));
        var albumWrap = new WrapPanel { ItemWidth = 168, ItemHeight = 220 };
        foreach (var group in ByAlbum())
        {
            var first = group.First();
            albumWrap.Children.Add(ReleaseCard(group.Key, first.Artist, "album"));
        }
        stack.Children.Add(albumWrap);

        return new Border { Child = stack, Margin = new Thickness(0, 0, 0, 40) };
    }

    // ---------------------------------------------------------------- Search

    private Control BuildSearchPage()
    {
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(H1("Buscar"));

        var searchRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        _catalogSearch.PlaceholderText = "Busca artistas, álbumes o pistas…";
        _catalogSearch.Classes.Add("input");
        InkControl(_catalogSearch, p => p.Foreground);
        Themed(_catalogSearch, (c, p) => c.Background = p.SecondaryBackground);
        _catalogSearch.KeyUp += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            _searchTerm = _catalogSearch.Text?.Trim() ?? "";
            RenderSearchResults();
        };
        searchRow.Children.Add(_catalogSearch);

        var button = AccentButton("Buscar");
        button.Margin = new Thickness(8, 0, 0, 0);
        button.Click += (_, _) =>
        {
            _searchTerm = _catalogSearch.Text?.Trim() ?? "";
            RenderSearchResults();
        };
        Grid.SetColumn(button, 1);
        searchRow.Children.Add(button);
        stack.Children.Add(searchRow);

        // Pestañas equivalentes a BaseTabs (Todo, Pistas, Álbumes, Artistas, Listas).
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(0, 4, 0, 10) };
        foreach (var (tab, label) in new[] { ("all", "Todo"), ("track", "Pistas"), ("album", "Álbumes"), ("artist", "Artistas"), ("playlist", "Listas") })
        {
            var tabButton = new Button
            {
                Content = label,
                Padding = new Thickness(14, 6),
                BorderThickness = new Thickness(0, 0, 0, 3),
                CornerRadius = new CornerRadius(0)
            };
            InkControl(tabButton, p => p.Foreground);
            Themed(tabButton, (c, p) => c.Background = Brushes("#00000000"));
            tabButton.Click += (_, _) =>
            {
                _searchTab = tab;
                RenderSearchResults();
            };
            _searchTabButtons.Add((tabButton, tab));
            tabs.Children.Add(tabButton);
        }
        stack.Children.Add(tabs);

        stack.Children.Add(_searchResultsHost);
        RenderSearchResults();
        return new Border { Child = stack, Margin = new Thickness(0, 0, 0, 40) };
    }

    private void RenderSearchResults()
    {
        _searchResultsHost.Children.Clear();

        foreach (var (button, tab) in _searchTabButtons)
        {
            var active = tab == _searchTab;
            button.BorderBrush = active ? _palette.Primary : Brushes("#00000000");
            button.Foreground = active ? _palette.Primary : _palette.Foreground;
        }

        if (_searchTerm.Length == 0)
        {
            _searchResultsHost.Children.Add(H2("Empezar a buscar!"));
            var hint = new TextBlock { Text = "Escribe un término y pulsa Enter.", TextWrapping = TextWrapping.Wrap };
            hint.Classes.Add("secondary");
            Ink(hint);
            _searchResultsHost.Children.Add(hint);
            return;
        }

        var results = LocalCatalog.Search(_searchTerm).ToList();
        var albums = results.GroupBy(t => t.Album).ToList();
        var artists = results.GroupBy(t => t.Artist).ToList();
        var playlists = results.GroupBy(t => t.Artist).ToList();

        if (results.Count == 0)
        {
            _searchResultsHost.Children.Add(H2("No se han encontrado resultados"));
            return;
        }

        if (_searchTab is "all" or "track")
        {
            _searchResultsHost.Children.Add(H2("Pistas"));
            if (results.Count == 0) _searchResultsHost.Children.Add(new TextBlock { Text = "No se han encontrado pistas" });
            else _searchResultsHost.Children.Add(Card(TrackTable(results)));
        }

        if (_searchTab is "all" or "album")
        {
            _searchResultsHost.Children.Add(H2("Álbumes"));
            if (albums.Count == 0) _searchResultsHost.Children.Add(new TextBlock { Text = "No se han encontrado álbumes" });
            else
            {
                var wrap = new WrapPanel { ItemWidth = 168, ItemHeight = 220 };
                foreach (var group in albums) wrap.Children.Add(ReleaseCard(group.Key, group.First().Artist, "album"));
                _searchResultsHost.Children.Add(wrap);
            }
        }

        if (_searchTab is "all" or "artist")
        {
            _searchResultsHost.Children.Add(H2("Artistas"));
            var list = new StackPanel { Spacing = 4 };
            foreach (var group in artists)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
                row.Children.Add(CoverPlaceholder("person", 22, 36));
                var name = new TextBlock { Text = group.Key, VerticalAlignment = VerticalAlignment.Center };
                Ink(name);
                row.Children.Add(name);
                list.Children.Add(Card(row));
            }
            _searchResultsHost.Children.Add(list);
        }

        if (_searchTab is "all" or "playlist")
        {
            _searchResultsHost.Children.Add(H2("Listas De Reproducción"));
            var wrap = new WrapPanel { ItemWidth = 168, ItemHeight = 220 };
            foreach (var group in playlists) wrap.Children.Add(ReleaseCard(group.Key, $"{group.Count()} pistas", "queue_music"));
            _searchResultsHost.Children.Add(wrap);
        }
    }

    // ---------------------------------------------------------------- Charts

    private Control BuildChartsPage()
    {
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(H1("Charts"));

        var note = new TextBlock
        {
            Text = "Los charts por país de Deezer requieren el servidor deemix de la versión Electron. " +
                   "Esta versión local muestra el catálogo incluido, ordenado por duración.",
            TextWrapping = TextWrapping.Wrap
        };
        note.Classes.Add("secondary");
        Ink(note);
        stack.Children.Add(Card(note));

        stack.Children.Add(H2("Catálogo local"));
        stack.Children.Add(Card(TrackTable(LocalCatalog.Tracks.OrderByDescending(t => t.DurationSeconds).ToList())));
        return new Border { Child = stack, Margin = new Thickness(0, 0, 0, 40) };
    }

    // ------------------------------------------------------------- Favorites

    private Control BuildFavoritesPage()
    {
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(H1("Favoritos"));

        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(0, 4, 0, 10) };
        foreach (var (tab, label) in new[] { ("playlist", "Listas de reproducción"), ("album", "Álbumes"), ("artist", "Artistas"), ("track", "Pistas") })
        {
            var tabButton = new Button
            {
                Content = label,
                Padding = new Thickness(14, 6),
                BorderThickness = new Thickness(0, 0, 0, 3),
                CornerRadius = new CornerRadius(0)
            };
            InkControl(tabButton, p => p.Foreground);
            Themed(tabButton, (c, p) => c.Background = Brushes("#00000000"));
            tabButton.Click += (_, _) =>
            {
                _favoritesTab = tab;
                RenderFavorites();
            };
            _favoritesTabButtons.Add((tabButton, tab));
            tabs.Children.Add(tabButton);
        }
        stack.Children.Add(tabs);
        stack.Children.Add(_favoritesHost);
        RenderFavorites();
        return new Border { Child = stack, Margin = new Thickness(0, 0, 0, 40) };
    }

    private void RenderFavorites()
    {
        _favoritesHost.Children.Clear();
        foreach (var (button, tab) in _favoritesTabButtons)
        {
            var active = tab == _favoritesTab;
            button.BorderBrush = active ? _palette.Primary : Brushes("#00000000");
            button.Foreground = active ? _palette.Primary : _palette.Foreground;
        }

        switch (_favoritesTab)
        {
            case "playlist":
                {
                    var wrap = new WrapPanel { ItemWidth = 168, ItemHeight = 220 };
                    foreach (var group in ByArtist()) wrap.Children.Add(ReleaseCard(group.Key, $"{group.Count()} pistas", "queue_music"));
                    if (wrap.Children.Count == 0) _favoritesHost.Children.Add(new TextBlock { Text = "No se han encontrado listas de reproducción" });
                    else _favoritesHost.Children.Add(wrap);
                    break;
                }
            case "album":
                {
                    var wrap = new WrapPanel { ItemWidth = 168, ItemHeight = 220 };
                    foreach (var group in ByAlbum()) wrap.Children.Add(ReleaseCard(group.Key, group.First().Artist, "album"));
                    if (wrap.Children.Count == 0) _favoritesHost.Children.Add(new TextBlock { Text = "No se han encontrado álbumes" });
                    else _favoritesHost.Children.Add(wrap);
                    break;
                }
            case "artist":
                {
                    var list = new StackPanel { Spacing = 4 };
                    foreach (var group in ByArtist())
                    {
                        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
                        row.Children.Add(CoverPlaceholder("person", 22, 36));
                        var name = new TextBlock { Text = group.Key, VerticalAlignment = VerticalAlignment.Center };
                        Ink(name);
                        row.Children.Add(name);
                        list.Children.Add(Card(row));
                    }
                    if (list.Children.Count == 0) list.Children.Add(new TextBlock { Text = "No se han encontrado artistas" });
                    _favoritesHost.Children.Add(list);
                    break;
                }
            default:
                {
                    var tracks = LocalCatalog.Tracks.ToList();
                    if (tracks.Count == 0) _favoritesHost.Children.Add(new TextBlock { Text = "No se han encontrado pistas" });
                    else _favoritesHost.Children.Add(Card(TrackTable(tracks)));
                    break;
                }
        }
    }

    // --------------------------------------------------------- Link Analyzer

    private Control BuildAnalyzerPage()
    {
        var stack = new StackPanel { Spacing = 12 };
        stack.Children.Add(H1("Analizar Enlaces"));

        var pasteRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var pasteButton = AccentButton("Pegar y analizar");
        pasteButton.Click += async (_, _) =>
        {
            try
            {
                var text = await Clipboard!.TryGetTextAsync();
                if (!string.IsNullOrWhiteSpace(text)) AnalyzeLink(text);
            }
            catch (Exception ex)
            {
                SetStatus($"No se pudo leer el portapapeles: {ex.Message}");
            }
        };
        pasteRow.Children.Add(pasteButton);
        var hint = new TextBlock
        {
            Text = "También puedes escribir un enlace en la barra superior y pulsar Enter.",
            VerticalAlignment = VerticalAlignment.Center
        };
        hint.Classes.Add("secondary");
        Ink(hint);
        pasteRow.Children.Add(hint);
        stack.Children.Add(pasteRow);

        stack.Children.Add(_analyzerHost);
        RenderAnalyzer();
        return new Border { Child = stack, Margin = new Thickness(0, 0, 0, 40) };
    }

    private void AnalyzeLink(string raw)
    {
        _analyzerRaw = raw.Trim();
        var parsed = LinkParser.Parse(_analyzerRaw);
        _analyzerResult = parsed.Source == LinkSource.Unknown ? null : parsed;
        RenderAnalyzer();
    }

    private void RenderAnalyzer()
    {
        _analyzerHost.Children.Clear();

        if (string.IsNullOrEmpty(_analyzerRaw))
        {
            var info = new TextBlock
            {
                Text = "Puedes usar esta sección para encontrar más información sobre el enlace que estás tratando de descargar.",
                TextWrapping = TextWrapping.Wrap
            };
            Ink(info);
            _analyzerHost.Children.Add(info);
            var useful = new TextBlock
            {
                Text = "Esto es útil si está tratando de descargar algunas pistas que no están disponibles en su país y quiere saber dónde están disponibles, por ejemplo.",
                TextWrapping = TextWrapping.Wrap
            };
            useful.Classes.Add("secondary");
            Ink(useful);
            _analyzerHost.Children.Add(useful);
            return;
        }

        if (_analyzerResult is null)
        {
            _analyzerHost.Children.Add(H2("Este enlace aún no está soportado"));
            var text = new TextBlock
            {
                Text = "Parece que este enlace aún no está soportado, intenta analizar otro.",
                TextWrapping = TextWrapping.Wrap
            };
            Ink(text);
            _analyzerHost.Children.Add(text);
            return;
        }

        var result = _analyzerResult;

        // Cabecera equivalente a la del Electron: portada, título y enlaces.
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 12) };
        var cover = CoverPlaceholder(result.Type == LinkType.Track ? "music_note" : result.Type == LinkType.Album ? "album" : result.Type == LinkType.Artist ? "person" : "queue_music", 48, 120);
        header.Children.Add(cover);

        var titleStack = new StackPanel { Spacing = 2, Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var title = new TextBlock
        {
            Text = $"{result.Type.ToString().ToLowerInvariant().capitalize()} · {result.OriginalUrl}",
            FontSize = 22,
            FontWeight = FontWeight.Bold,
            TextWrapping = TextWrapping.Wrap
        };
        Ink(title);
        titleStack.Children.Add(title);
        var subtitle = new TextBlock { Text = $"Origen: {result.Source} · ID: {result.Id ?? "—"}" };
        subtitle.Classes.Add("secondary");
        Ink(subtitle);
        titleStack.Children.Add(subtitle);
        Grid.SetColumn(titleStack, 1);
        header.Children.Add(titleStack);

        var download = FlatIconButton("get_app", "Descargar", () =>
        {
            _queue.Enqueue(result);
            RefreshQueue();
            if (!_downloadBarExpanded) ToggleDownloadBar();
            Log($"Encolado: {result.OriginalUrl}");
        }, 30);
        Grid.SetColumn(download, 2);
        header.Children.Add(download);
        _analyzerHost.Children.Add(header);

        var table = new StackPanel { Spacing = 0 };
        void Row(string label, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(0, 2) };
            var labelBlock = new TextBlock { Text = label, Width = 200, FontWeight = FontWeight.SemiBold };
            Ink(labelBlock);
            grid.Children.Add(labelBlock);
            var valueBlock = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap };
            Ink(valueBlock);
            Grid.SetColumn(valueBlock, 1);
            grid.Children.Add(valueBlock);
            table.Children.Add(grid);
        }
        Row("Tipo", result.Type.ToString());
        Row("Origen", result.Source.ToString());
        Row("ID", result.Id ?? "—");
        Row("Enlace", result.OriginalUrl);
        Row("Archivo local", result.Query ?? "—");
        Row("Duración", "—");
        Row("Disponible", "Solo disponible con el servidor deemix (versión Electron)");

        _analyzerHost.Children.Add(Card(table));
    }

    // -------------------------------------------------------------- Settings

    private Control BuildSettingsPage()
    {
        var stack = new StackPanel { Spacing = 4 };
        stack.Children.Add(H1("Configuración"));

        // Login (equivalente al grupo “Iniciar Sesión”).
        var login = new StackPanel { Spacing = 8 };
        var arlLabel = new TextBlock { Text = "ARL (requiere el servidor deemix)" };
        Ink(arlLabel);
        login.Children.Add(arlLabel);
        _arlInput.PlaceholderText = "ARL";
        _arlInput.PasswordChar = '●';
        _arlInput.Classes.Add("input");
        InkControl(_arlInput, p => p.Foreground);
        Themed(_arlInput, (c, p) => c.Background = p.SecondaryBackground);
        login.Children.Add(_arlInput);
        var arlButton = AccentButton("Actualizar");
        arlButton.HorizontalAlignment = HorizontalAlignment.Left;
        arlButton.Click += (_, _) => SetStatus("El inicio de sesión con ARL requiere el servidor deemix (versión Electron).");
        login.Children.Add(arlButton);
        stack.Children.Add(Group("Iniciar Sesión", "person", login));

        // Apariencia (tema + sidebar delgada).
        var appearance = new StackPanel { Spacing = 10 };
        var themeCaption = new TextBlock { Text = "Tema" };
        Ink(themeCaption);
        appearance.Children.Add(themeCaption);
        appearance.Children.Add(BuildThemeDots());
        _slimCheckbox.IsChecked = _slimSidebar;
        InkControl(_slimCheckbox, p => p.Foreground);
        _slimCheckbox.IsCheckedChanged += (_, _) => ApplySlimSidebar(_slimCheckbox.IsChecked == true);
        appearance.Children.Add(_slimCheckbox);
        stack.Children.Add(Group("Apariencia", "web", appearance));

        // Ruta de descarga.
        var folder = new StackPanel { Spacing = 8 };
        _downloadDirInput.Text = _downloadDirectory;
        _downloadDirInput.Classes.Add("input");
        InkControl(_downloadDirInput, p => p.Foreground);
        Themed(_downloadDirInput, (c, p) => c.Background = p.SecondaryBackground);
        folder.Children.Add(_downloadDirInput);
        var pickFolder = AccentButton("Seleccionar carpeta…");
        pickFolder.HorizontalAlignment = HorizontalAlignment.Left;
        pickFolder.Click += async (_, _) => await PickDownloadFolderAsync();
        folder.Children.Add(pickFolder);
        stack.Children.Add(Group("Ruta de descarga", "folder", folder));

        // Descargas.
        var downloads = new StackPanel { Spacing = 8 };
        var concurrencyCaption = new TextBlock { Text = "Descargas simultáneas (multihilo)" };
        Ink(concurrencyCaption);
        downloads.Children.Add(concurrencyCaption);
        InkControl(_concurrencyInput, p => p.Foreground);
        downloads.Children.Add(_concurrencyInput);
        var processAll = AccentButton("Procesar todas (multihilo)");
        processAll.HorizontalAlignment = HorizontalAlignment.Left;
        processAll.Click += async (_, _) => await ProcessAllAsync();
        downloads.Children.Add(processAll);
        stack.Children.Add(Group("Descargas", "get_app", downloads));

        // Etiquetas ID3v1 (funcionalidad existente conservada).
        stack.Children.Add(Group("Etiquetas ID3v1", "bookmarks", BuildTagsPanel()));

        // Ecualizador (funcionalidad existente conservada).
        stack.Children.Add(Group("Ecualizador", "equalizer", BuildEqualizerPanel()));

        // Spotify (equivalente al grupo del Electron, sin servidor).
        var spotify = new TextBlock
        {
            Text = "Las listas de Spotify requieren el servidor deemix de la versión Electron (client ID/secret y conexión).",
            TextWrapping = TextWrapping.Wrap
        };
        spotify.Classes.Add("secondary");
        Ink(spotify);
        stack.Children.Add(Group("Spotify", "music_note", spotify));

        return new Border { Child = stack, Margin = new Thickness(0, 0, 0, 40) };
    }

    private Expander Group(string title, string icon, Control content)
    {
        var iconBlock = Glyph(icon, 22);
        IconInk(iconBlock, p => p.Primary);
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        header.Children.Add(iconBlock);
        var titleBlock = new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        Ink(titleBlock);
        header.Children.Add(titleBlock);

        var expander = new Expander { Header = header, Content = content, IsExpanded = false, Padding = new Thickness(4, 8) };
        Themed(expander, (c, p) => c.BorderBrush = p.TableHighlight);
        return expander;
    }

    private StackPanel BuildThemeDots()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14 };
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
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(13),
                Background = Brushes(color),
                BorderThickness = new Thickness(theme == _themeName ? 3 : 1),
                Padding = new Thickness(0)
            };
            ToolTip.SetTip(button, theme);
            AutomationProperties.SetName(button, $"Tema {theme}");
            BorderInk(button, p => p.TableHighlight);
            button.Click += (_, _) => ApplyTheme(theme);
            _themeButtons.Add((button, theme));
            row.Children.Add(button);
        }
        return row;
    }

    private async Task PickDownloadFolderAsync()
    {
        try
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "Seleccionar carpeta de descargas",
                AllowMultiple = false
            });
            if (folders.Count > 0)
            {
                _downloadDirectory = folders[0].Path.LocalPath;
                _downloadDirInput.Text = _downloadDirectory;
                SetStatus($"Carpeta de descargas: {_downloadDirectory}");
            }
        }
        catch (Exception ex)
        {
            SetStatus($"No se pudo abrir el selector de carpetas: {ex.Message}");
        }
    }

    // Paneles funcionales existentes (etiquetas y ecualizador).
    private Control BuildTagsPanel()
    {
        foreach (var box in new[] { _tagPath, _tagTitle, _tagArtist, _tagAlbum })
        {
            box.Classes.Add("input");
            InkControl(box, p => p.Foreground);
            Themed(box, (c, p) => c.Background = p.SecondaryBackground);
        }

        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(new TextBlock { Text = "Archivo MP3" });
        panel.Children.Add(_tagPath);
        var browse = AccentButton("Seleccionar MP3…");
        browse.HorizontalAlignment = HorizontalAlignment.Left;
        browse.Click += async (_, _) => await PickMp3Async();
        panel.Children.Add(browse);
        panel.Children.Add(new TextBlock { Text = "Título" });
        panel.Children.Add(_tagTitle);
        panel.Children.Add(new TextBlock { Text = "Artista" });
        panel.Children.Add(_tagArtist);
        panel.Children.Add(new TextBlock { Text = "Álbum" });
        panel.Children.Add(_tagAlbum);

        var write = AccentButton("Escribir etiquetas ID3v1");
        write.HorizontalAlignment = HorizontalAlignment.Left;
        write.Click += async (_, _) =>
        {
            try
            {
                var track = new Track("manual", _tagTitle.Text ?? string.Empty, _tagArtist.Text ?? string.Empty, _tagAlbum.Text ?? string.Empty, 0, string.Empty);
                var path = _tagPath.Text ?? string.Empty;
                await Task.Run(() => MetadataTagger.WriteId3v1(path, track));
                Log("Etiquetas ID3v1 escritas correctamente.");
            }
            catch (Exception ex)
            {
                SetStatus($"Error al etiquetar: {ex.Message}");
            }
        };
        panel.Children.Add(write);

        var note = new TextBlock { Text = "Solo MP3/ID3v1. FLAC/Vorbis no implementado en esta versión.", TextWrapping = TextWrapping.Wrap };
        note.Classes.Add("subtitle");
        Ink(note);
        panel.Children.Add(note);
        return panel;
    }

    private Control BuildEqualizerPanel()
    {
        var names = new[] { "Graves · 80 Hz", "Medios · 400 Hz", "Agudos · 8000 Hz" };
        var panel = new StackPanel { Spacing = 12 };

        for (var band = 0; band < 3; band++)
        {
            var index = band;
            var label = new TextBlock { Text = $"{names[band]}: 0 dB" };
            Ink(label);
            _bandLabels[band] = label;
            var slider = new Slider { Minimum = -12, Maximum = 12, Value = 0, TickFrequency = 1 };
            slider.PropertyChanged += (_, e) =>
            {
                if (e.Property != Slider.ValueProperty) return;
                var gain = (float)slider.Value;
                _equalizer.SetGain(index, gain);
                _bandLabels[index].Text = $"{names[index]}: {gain:+0;-0;0} dB";
            };
            panel.Children.Add(label);
            panel.Children.Add(slider);
        }

        var note = new TextBlock
        {
            Text = "Ecualizador peaking de 3 bandas del Core (biquad). La reproducción de audio no está integrada en esta versión.",
            TextWrapping = TextWrapping.Wrap
        };
        note.Classes.Add("subtitle");
        Ink(note);
        panel.Children.Add(note);
        return panel;
    }

    private async Task PickMp3Async()
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                AllowMultiple = false,
                Title = "Seleccionar MP3",
                FileTypeFilter = [new FilePickerFileType("MP3") { Patterns = ["*.mp3"] }]
            });
            if (files.Count > 0) _tagPath.Text = files[0].Path.LocalPath;
        }
        catch (Exception ex)
        {
            SetStatus($"No se pudo abrir el selector de archivos: {ex.Message}");
        }
    }

    // ----------------------------------------------------------------- About

    private Control BuildAboutPage()
    {
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(H1("Acerca De"));

        var online = NetworkInterface.GetIsNetworkAvailable();
        var pill = new Border
        {
            CornerRadius = new CornerRadius(20),
            Padding = new Thickness(14, 6),
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = Brushes(online ? "#2E9E5B" : "#E5484D"),
            Child = new TextBlock
            {
                Text = online ? "EN LÍNEA" : "SIN CONEXIÓN",
                FontSize = 12,
                FontWeight = FontWeight.Bold,
                Foreground = Brushes("#FFFFFF")
            }
        };
        stack.Children.Add(pill);

        void Line(string text)
        {
            var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
            Ink(block);
            stack.Children.Add(block);
        }

        Line($"Versión de la UI (Avalonia): 12.2.1");
        Line($"Versión actual: {AppVersion}");
        Line($"Runtime: .NET {DotNetMajor} ({Environment.Version})");
        Line("Biblioteca deemix: no incluida en esta UI (sin servidor JS)");
        Line($"Sistema: {System.Runtime.InteropServices.RuntimeInformation.OSDescription} · {System.Runtime.InteropServices.RuntimeInformation.OSArchitecture}");

        stack.Children.Add(H2("Enlaces útiles"));
        var links = new StackPanel { Spacing = 4 };
        foreach (var (label, url) in new[]
        {
            ("🌍 Repositorio GitHub (deemixclone)", "https://github.com/barriagada666-collab/deemixclone"),
            ("🚀 Repositorio GitLab (deemix-gui)", "https://gitlab.com/barriagada666/deemix-gui"),
            ("💻 WebUI de deemix", "https://gitlab.com/barriagada666/deemix-webui"),
            ("🤖 Subreddit de deemix", "https://www.reddit.com/r/deemix"),
            ("📰 Canal de noticias", "https://tg.deemix.app")
        })
        {
            var linkButton = new Button
            {
                Content = label,
                Background = Brushes("#00000000"),
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            InkControl(linkButton, p => p.Primary);
            var target = url;
            linkButton.Click += async (_, _) =>
            {
                try
                {
                    await Launcher.LaunchUriAsync(new Uri(target));
                }
                catch (Exception ex)
                {
                    SetStatus($"No se pudo abrir el enlace: {ex.Message}");
                }
            };
            links.Children.Add(linkButton);
        }
        stack.Children.Add(links);

        stack.Children.Add(H2("Licencia"));
        Line("GNU General Public License v3.0 (GPL-3.0-only). Este programa es software libre: puedes redistribuirlo y/o modificarlo bajo los términos de la GPL publicada por la Free Software Foundation.");
        return new Border { Child = stack, Margin = new Thickness(0, 0, 0, 40) };
    }

    // -------------------------------------------------------- cola de descargas

    private void RefreshQueue()
    {
        _queueItemsHost.Children.Clear();
        var items = _queue.Items;
        _queueCountLabel.Text = items.Count == 0 ? "Cola vacía" : $"{items.Count} elemento(s) en cola";

        if (items.Count == 0)
        {
            var empty = new TextBlock { Text = "No hay descargas en la cola.", TextWrapping = TextWrapping.Wrap };
            empty.Classes.Add("secondary");
            Ink(empty);
            _queueItemsHost.Children.Add(empty);
            return;
        }

        foreach (var item in items)
        {
            var (glyph, color) = item.Status switch
            {
                DownloadStatus.Queued => ("schedule", _palette.Muted),
                DownloadStatus.Downloading => ("downloading", _palette.Primary),
                DownloadStatus.Completed => ("check_circle", Brushes("#2E9E5B")),
                _ => ("error", Brushes("#E5484D"))
            };

            var info = new StackPanel { Spacing = 2, Margin = new Thickness(10, 0, 0, 0) };
            var title = new TextBlock
            {
                Text = item.LocalPath is not null ? System.IO.Path.GetFileName(item.LocalPath) : item.Link.OriginalUrl,
                TextTrimming = TextTrimming.CharacterEllipsis,
                FontSize = 13,
                FontWeight = FontWeight.SemiBold
            };
            Ink(title);
            info.Children.Add(title);

            var detail = new TextBlock
            {
                Text = item.Error ?? $"{item.Link.Source}/{item.Link.Type} · {item.Status}",
                FontSize = 11,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            detail.Classes.Add("secondary");
            Ink(detail);
            info.Children.Add(detail);

            var statusIcon = Glyph(glyph, 22);
            statusIcon.Fill = color;

            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
            grid.Children.Add(CoverPlaceholder("music_note", 16, 36));
            Grid.SetColumn(info, 1);
            grid.Children.Add(info);
            Grid.SetColumn(statusIcon, 2);
            grid.Children.Add(statusIcon);

            var row = new Border
            {
                Child = grid,
                Padding = new Thickness(8),
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1)
            };
            Themed(row, (c, p) => c.BorderBrush = p.TableHighlight);
            _queueItemsHost.Children.Add(row);
        }
    }

    private void SetProcessingButtonsEnabled(bool enabled)
    {
        if (_processButton is not null) _processButton.IsEnabled = enabled;
        if (_processAllButton is not null) _processAllButton.IsEnabled = enabled;
    }

    private async Task ProcessOneAsync()
    {
        SetProcessingButtonsEnabled(false);
        using var cts = new CancellationTokenSource();
        _processingCts = cts;
        try
        {
            var item = await Task.Run(() => _queue.ProcessOne(link => LocalFileDownloader.Download(link, _downloadDirectory)));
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
            _processingCts = null;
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
            var parallelism = (int)(_concurrencyInput.Value ?? 4);
            SetStatus($"Procesando descargas en paralelo (máx. {parallelism} hilos)…");
            var results = await _queue.ProcessAsync(
                link => LocalFileDownloader.DownloadAsync(link, _downloadDirectory, token),
                maxDegreeOfParallelism: parallelism,
                cancellationToken: token);
            RefreshQueue();
            var failures = results.Count(r => r.Status == DownloadStatus.Failed);
            Log(failures == 0
                ? $"Procesadas {results.Count} descarga(s) sin errores."
                : $"Procesadas {results.Count} descarga(s); {failures} con error.");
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

    private void OnCleanQueue()
    {
        _queue.Clear();
        RefreshQueue();
        SetStatus("Cola limpiada.");
    }

    private void OnCancelQueue()
    {
        _processingCts?.Cancel();
        _queue.Clear();
        RefreshQueue();
        SetStatus("Descargas canceladas.");
    }

    private void OpenDownloadsFolder()
    {
        try
        {
            System.IO.Directory.CreateDirectory(_downloadDirectory);
            _ = Launcher.LaunchDirectoryInfoAsync(new System.IO.DirectoryInfo(_downloadDirectory));
        }
        catch (Exception ex)
        {
            SetStatus($"No se pudo abrir la carpeta: {ex.Message}");
        }
    }
}

internal static class StringExtensions
{
    public static string capitalize(this string value) =>
        string.IsNullOrEmpty(value) ? value : char.ToUpperInvariant(value[0]) + value[1..];
}
