using System.Media;
using System.Windows.Forms;
using DeemixClone.Core;

namespace DeemixClone.UI;

/// <summary>Ventana principal. Construida por código, sin archivos .Designer.cs.</summary>
public sealed class MainForm : Form
{
    private readonly DownloadQueue _queue = new();
    private readonly SoundPlayer _player = new();

    private readonly TextBox _linkInput = new() { Dock = DockStyle.Top, PlaceholderText = "Enlace Deezer/Spotify/Apple/YouTube, ISRC o archivo local" };
    private readonly ListBox _queueList = new() { Dock = DockStyle.Fill };
    private readonly TextBox _audioPath = new() { Dock = DockStyle.Top, ReadOnly = true };
    private readonly TextBox _tagPath = new() { Dock = DockStyle.Top, ReadOnly = true };
    private readonly TextBox _tagTitle = new() { Dock = DockStyle.Top, PlaceholderText = "Título" };
    private readonly TextBox _tagArtist = new() { Dock = DockStyle.Top, PlaceholderText = "Artista" };
    private readonly TextBox _tagAlbum = new() { Dock = DockStyle.Top, PlaceholderText = "Álbum" };

    public MainForm()
    {
        Text = "DeemixClone v1.0.0 — .NET 11";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new System.Drawing.Size(980, 620);
        MinimumSize = new System.Drawing.Size(760, 480);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(BuildCatalogTab());
        tabs.TabPages.Add(BuildDownloadsTab());
        tabs.TabPages.Add(BuildTagsTab());
        tabs.TabPages.Add(BuildPlayerTab());
        tabs.TabPages.Add(BuildAboutTab());
        Controls.Add(tabs);
    }

    private TabPage BuildCatalogTab()
    {
        var page = new TabPage("Catálogo");
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            DataSource = LocalCatalog.Tracks.ToList()
        };
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Track.Title), HeaderText = "Título", Width = 240 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Track.Artist), HeaderText = "Artista", Width = 180 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Track.Album), HeaderText = "Álbum", Width = 220 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Track.DurationSeconds), HeaderText = "Segundos", Width = 90 });
        page.Controls.Add(grid);
        return page;
    }

    private TabPage BuildDownloadsTab()
    {
        var page = new TabPage("Descargas");

        var addButton = new Button { Text = "Agregar enlace", Dock = DockStyle.Top };
        addButton.Click += (_, _) =>
        {
            var parsed = LinkParser.Parse(_linkInput.Text);
            var item = _queue.Enqueue(parsed);
            RefreshQueue();
            _linkInput.Clear();
            try
            {
                DataPaths.AppendLog($"Enlace agregado: {parsed.Source}/{parsed.Type}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo escribir el log: {ex.Message}", "DeemixClone", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            if (parsed.Source == LinkSource.Unknown)
                MessageBox.Show("El enlace no fue reconocido; se agregó como desconocido.", "DeemixClone", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _ = item;
        };

        var processButton = new Button { Text = "Procesar siguiente", Dock = DockStyle.Top };
        processButton.Click += (_, _) =>
        {
            try
            {
                var item = _queue.ProcessOne(link => LocalFileDownloader.Download(link, DataPaths.DownloadsDirectory));
                RefreshQueue();
                try
                {
                    DataPaths.AppendLog($"Descarga {item.Status}: {item.LocalPath ?? item.Error}");
                }
                catch (Exception logEx)
                {
                    MessageBox.Show($"No se pudo escribir el log: {logEx.Message}", "DeemixClone", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                if (item.Status == DownloadStatus.Failed)
                    MessageBox.Show(item.Error, "Descarga no completada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Cola vacía", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error de descarga", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };

        var processAllButton = new Button { Text = "Procesar todas (multihilo)", Dock = DockStyle.Top };
        processAllButton.Click += async (_, _) =>
        {
            try
            {
                var results = await Task.Run(() => _queue.ProcessAsync(
                    link => Task.Run(() => LocalFileDownloader.Download(link, DataPaths.DownloadsDirectory)),
                    maxDegreeOfParallelism: 4));

                RefreshQueue();
                try
                {
                    DataPaths.AppendLog($"Procesadas {results.Count} descargas (paralelo, max 4 hilos)");
                }
                catch (Exception logEx)
                {
                    MessageBox.Show($"No se pudo escribir el log: {logEx.Message}", "DeemixClone", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                var failures = results.Where(r => r.Status == DownloadStatus.Failed).ToList();
                if (failures.Count > 0)
                {
                    var details = string.Join(Environment.NewLine, failures.Select(f => $"{f.Link.Source}/{f.Link.Type}: {f.Error}"));
                    MessageBox.Show($"Fallaron {failures.Count} descarga(s):\n{details}", "Descarga no completada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Cola vacía", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error de descarga", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };

        var label = new Label { Text = "Cola de descargas (v1.0.0: archivos locales; descarga remota documentada como brecha)", Dock = DockStyle.Top, Height = 32 };
        page.Controls.Add(_queueList);
        page.Controls.Add(processButton);
        page.Controls.Add(processAllButton);
        page.Controls.Add(addButton);
        page.Controls.Add(_linkInput);
        page.Controls.Add(label);
        return page;
    }

    private void RefreshQueue()
    {
        _queueList.Items.Clear();
        foreach (var item in _queue.Items)
            _queueList.Items.Add($"{item.Status,-11} {item.Link.Source}/{item.Link.Type} {item.LocalPath ?? item.Error ?? item.Link.OriginalUrl}");
    }

    private TabPage BuildTagsTab()
    {
        var page = new TabPage("Etiquetas (ID3v1)");
        var browse = new Button { Text = "Seleccionar MP3", Dock = DockStyle.Top };
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "MP3|*.mp3" };
            if (dialog.ShowDialog() == DialogResult.OK) _tagPath.Text = dialog.FileName;
        };

        var write = new Button { Text = "Escribir etiquetas", Dock = DockStyle.Top };
        write.Click += (_, _) =>
        {
            try
            {
                var track = new Track("manual", _tagTitle.Text, _tagArtist.Text, _tagAlbum.Text, 0, string.Empty);
                MetadataTagger.WriteId3v1(_tagPath.Text, track);
                DataPaths.AppendLog($"Etiquetas escritas en {_tagPath.Text}");
                MessageBox.Show("Etiquetas ID3v1 escritas correctamente.", "DeemixClone", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error al etiquetar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };

        var note = new Label { Dock = DockStyle.Top, Height = 30, Text = "Solo MP3/ID3v1. FLAC/Vorbis no implementado en v1.0.0." };
        page.Controls.Add(_tagAlbum);
        page.Controls.Add(_tagArtist);
        page.Controls.Add(_tagTitle);
        page.Controls.Add(_tagPath);
        page.Controls.Add(note);
        page.Controls.Add(write);
        page.Controls.Add(browse);
        return page;
    }

    private TabPage BuildPlayerTab()
    {
        var page = new TabPage("Reproductor");
        var browse = new Button { Text = "Seleccionar WAV", Dock = DockStyle.Top };
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "WAV|*.wav" };
            if (dialog.ShowDialog() == DialogResult.OK) _audioPath.Text = dialog.FileName;
        };

        var play = new Button { Text = "Reproducir", Dock = DockStyle.Top };
        play.Click += (_, _) => PlayAudio();

        var stop = new Button { Text = "Detener", Dock = DockStyle.Top };
        stop.Click += (_, _) => _player.Stop();

        var note = new Label { Dock = DockStyle.Top, Height = 32, Text = "Reproductor básico: solo WAV (SoundPlayer). MP3/FLAC no implementado en v1.0.0." };
        page.Controls.Add(_audioPath);
        page.Controls.Add(note);
        page.Controls.Add(stop);
        page.Controls.Add(play);
        page.Controls.Add(browse);
        return page;
    }

    private void PlayAudio()
    {
        if (string.IsNullOrWhiteSpace(_audioPath.Text) || !File.Exists(_audioPath.Text))
        {
            MessageBox.Show("Seleccione un archivo WAV válido.", "DeemixClone", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            _player.SoundLocation = _audioPath.Text;
            _player.Load();
            _player.Play();
            DataPaths.AppendLog($"Reproduciendo {_audioPath.Text}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error de audio", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static TabPage BuildAboutTab()
    {
        string dataDirectory;
        string logFile;
        try
        {
            dataDirectory = DataPaths.UserDataDirectory;
            logFile = DataPaths.LogFile;
        }
        catch (Exception ex)
        {
            dataDirectory = $"No disponible: {ex.Message}";
            logFile = "No disponible";
        }

        var page = new TabPage("Acerca de");
        var text = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            Text = "DeemixClone v1.0.0\r\n" +
                   "Rewrite de escritorio del proyecto deemixclone original (React/TypeScript).\r\n" +
                   "Target: net11.0-windows | C# 15 | .NET 11 SDK 11.0.101\r\n" +
                   "Instalador: Inno Setup 7.1.1 (x64)\r\n" +
                   "Distribuciones: self-contained, single-file, sin runtime externo.\r\n" +
                   "Datos persistentes: " + dataDirectory + "\r\n" +
                   "Registro: " + logFile
        };
        page.Controls.Add(text);
        return page;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _player.Dispose();
        base.Dispose(disposing);
    }
}
