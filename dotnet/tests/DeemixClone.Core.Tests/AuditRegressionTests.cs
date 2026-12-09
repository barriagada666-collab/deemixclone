using DeemixClone.Core;
using Xunit;

namespace DeemixClone.Core.Tests;

/// <summary>Regresiones de la auditoría integral (carreras, validación, corrupción silenciosa).</summary>
public sealed class AuditRegressionTests
{
    // ---------- DownloadQueue: atomicidad / concurrencia ----------

    [Fact]
    public void ProcessOne_Concurrente_ProcesandoUnSoloItemUnaVez()
    {
        var queue = new DownloadQueue();
        queue.Enqueue(LinkParser.Parse("C:/a.mp3"));
        var calls = 0;
        var successes = 0;

        Parallel.For(0, 8, _ =>
        {
            try
            {
                queue.ProcessOne(_ =>
                {
                    Interlocked.Increment(ref calls);
                    Thread.Sleep(20);
                    return "salida.mp3";
                });
                Interlocked.Increment(ref successes);
            }
            catch (InvalidOperationException)
            {
                // Esperado: solo un llamador reclama el único ítem.
            }
        });

        Assert.Equal(1, calls);
        Assert.Equal(1, successes);
    }

    [Fact]
    public async Task ProcessAsync_SegundaLlamadaConcurrente_LanzaSinReprocesar()
    {
        var queue = new DownloadQueue();
        queue.Enqueue(LinkParser.Parse("C:/a.mp3"));
        var calls = 0;

        var first = queue.ProcessAsync(async _ =>
        {
            Interlocked.Increment(ref calls);
            await Task.Delay(250);
            return "a.mp3";
        }, maxDegreeOfParallelism: 1);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            queue.ProcessAsync(_ => Task.FromResult("x.mp3"), maxDegreeOfParallelism: 1));

        var results = await first;
        Assert.Single(results);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task ProcessAsync_Cancelacion_DevuelveNoIniciadosAQueued()
    {
        var queue = new DownloadQueue();
        var first = queue.Enqueue(LinkParser.Parse("C:/a.mp3"));
        var second = queue.Enqueue(LinkParser.Parse("C:/b.mp3"));
        var secondCalls = 0;
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAsync<OperationCanceledException>(() => queue.ProcessAsync(async link =>
        {
            if (link.OriginalUrl.Contains("b.mp3"))
            {
                Interlocked.Increment(ref secondCalls);
                return "b.mp3";
            }
            await Task.Delay(400);
            return "a.mp3";
        }, maxDegreeOfParallelism: 1, cancellationToken: cts.Token));

        Assert.Equal(DownloadStatus.Completed, first.Status);
        Assert.Equal(DownloadStatus.Queued, second.Status);
        Assert.Equal(0, secondCalls);
    }

    [Fact]
    public async Task ProcessAsync_ClearDuranteProceso_NoReportaHuerfanos()
    {
        var queue = new DownloadQueue();
        queue.Enqueue(LinkParser.Parse("C:/a.mp3"));

        var processing = queue.ProcessAsync(async _ =>
        {
            await Task.Delay(250);
            return "a.mp3";
        }, maxDegreeOfParallelism: 1);

        queue.Clear();
        var results = await processing;

        Assert.Empty(results);
        Assert.Empty(queue.Items);
    }

    [Fact]
    public void ArgumentosNulos_LanzanArgumentNullException()
    {
        var queue = new DownloadQueue();
        Assert.Throws<ArgumentNullException>(() => queue.Enqueue(null!));
        Assert.Throws<ArgumentNullException>(() => queue.ProcessOne(null!));
        Assert.Throws<ArgumentNullException>(() => new DownloadItem(null!));
    }

    [Fact]
    public async Task ProcessAsync_DelegaNulo_LanzaArgumentNullException()
    {
        var queue = new DownloadQueue();
        queue.Enqueue(LinkParser.Parse("C:/a.mp3"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => queue.ProcessAsync(null!, 1));
    }

    // ---------- MetadataTagger ----------

    [Fact]
    public void Tagger_RechazaNoAsciiSinTocarElArchivo()
    {
        var temp = TempFile(".mp3", [1, 2, 3]);
        try
        {
            var track = new Track("x", "Canción del Niño", "A", "B", 0, string.Empty);
            Assert.Throws<ArgumentException>(() => MetadataTagger.WriteId3v1(temp, track));
            Assert.Equal(3, new FileInfo(temp).Length);
        }
        finally { DeleteQuiet(temp); }
    }

    [Fact]
    public void Tagger_RechazaExtensionNoMp3()
    {
        var temp = TempFile(".wav", [1, 2, 3]);
        try
        {
            var track = new Track("x", "T", "A", "B", 0, string.Empty);
            Assert.Throws<ArgumentException>(() => MetadataTagger.WriteId3v1(temp, track));
            Assert.Equal(3, new FileInfo(temp).Length);
        }
        finally { DeleteQuiet(temp); }
    }

    [Fact]
    public void Tagger_GeneroEs255SinGeneroYCampoNuloRechazado()
    {
        var temp = TempFile(".mp3", [1]);
        try
        {
            MetadataTagger.WriteId3v1(temp, new Track("x", "T", "A", "B", 0, string.Empty));
            var bytes = File.ReadAllBytes(temp);
            Assert.Equal(255, bytes[^1]);

            Assert.Throws<ArgumentNullException>(() => MetadataTagger.WriteId3v1(temp, null!));
            Assert.Throws<ArgumentNullException>(() =>
                MetadataTagger.WriteId3v1(temp, new Track("x", null!, "A", "B", 0, string.Empty)));
        }
        finally { DeleteQuiet(temp); }
    }

    // ---------- LinkParser estricto ----------

    [Theory]
    [InlineData("https://evil-deezer.com/track/123")]
    [InlineData("https://xdeezer.com/track/123")]
    [InlineData("https://deezer.com.evil.com/track/123")]
    [InlineData("prefix https://www.deezer.com/track/999 suffix")]
    [InlineData("https://youtu.be/dQw4w9WgXcQEXTRA")]
    [InlineData("https://open.spotify.com/track/abc")]
    [InlineData("https://servidor.ejemplo/cancion.mp3")]
    [InlineData("https://www.deezer.com/track/abc123")]
    public void Parse_HostsYEIdsFalsos_SonUnknown(string input)
    {
        Assert.Equal(LinkSource.Unknown, LinkParser.Parse(input).Source);
    }

    [Theory]
    [InlineData("https://www.deezer.com/en/track/3134036", LinkSource.Deezer, "3134036")]
    [InlineData("https://music.apple.com/cl/album/x/12345", LinkSource.Apple, "12345")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", LinkSource.YouTube, "dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ", LinkSource.YouTube, "dQw4w9WgXcQ")]
    public void Parse_URLsRealesConVariantes(string input, LinkSource source, string id)
    {
        var parsed = LinkParser.Parse(input);
        Assert.Equal(source, parsed.Source);
        Assert.Equal(id, parsed.Id);
    }

    // ---------- Equalizer ----------

    [Fact]
    public void Equalizer_NaNInfinitoYSampleRateInvalido_Lanzan()
    {
        var eq = new PeakingEqualizer();
        Assert.Throws<ArgumentOutOfRangeException>(() => eq.SetGain(0, float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => eq.SetGain(0, float.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PeakingEqualizer(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PeakingEqualizer(-1));
    }

    // ---------- DataPaths / LocalFileDownloader ----------

    [Fact]
    public void AppendLog_Concurrente_NoPierdeLineas()
    {
        var root = Path.Combine(Path.GetTempPath(), $"deemix-log-{Guid.NewGuid():N}");
        try
        {
            var log = DataPaths.GetLogFile(root);
            Parallel.For(0, 50, i => DataPaths.AppendLog($"mensaje-{i}", log));
            var lines = File.ReadAllLines(log).Where(l => l.Length > 0).ToArray();
            Assert.Equal(50, lines.Length);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void Downloader_RutaInexistente_FileNotFoundYAutoCopiaSegura()
    {
        var root = Path.Combine(Path.GetTempPath(), $"deemix-dl2-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(root);
            var missing = LinkParser.Parse(Path.Combine(root, "no-existe.mp3"));
            Assert.Equal(LinkSource.Direct, missing.Source);
            var ex = Assert.Throws<FileNotFoundException>(() =>
                LocalFileDownloader.Download(missing, Path.Combine(root, "descargas")));
            Assert.Contains("no-existe.mp3", ex.Message);

            // Auto-copia: el origen ya vive en el directorio de descargas.
            var downloads = Path.Combine(root, "descargas");
            Directory.CreateDirectory(downloads);
            var ownFile = Path.Combine(downloads, "tema.mp3");
            File.WriteAllBytes(ownFile, [9, 9]);
            var result = LocalFileDownloader.Download(LinkParser.Parse(ownFile), downloads);
            Assert.Equal(Path.GetFullPath(ownFile), result);
            Assert.Equal(2, new FileInfo(ownFile).Length);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void Downloader_MismoNombre_DestinoUnicoSinSobrescribir()
    {
        var root = Path.Combine(Path.GetTempPath(), $"deemix-dl3-{Guid.NewGuid():N}");
        try
        {
            var dirA = Path.Combine(root, "a");
            var dirB = Path.Combine(root, "b");
            var downloads = Path.Combine(root, "descargas");
            Directory.CreateDirectory(dirA);
            Directory.CreateDirectory(dirB);
            var fileA = Path.Combine(dirA, "tema.mp3");
            var fileB = Path.Combine(dirB, "tema.mp3");
            File.WriteAllBytes(fileA, [1]);
            File.WriteAllBytes(fileB, [2, 2]);

            var destA = LocalFileDownloader.Download(LinkParser.Parse(fileA), downloads);
            var destB = LocalFileDownloader.Download(LinkParser.Parse(fileB), downloads);

            Assert.NotEqual(destA, destB);
            Assert.Equal(1, new FileInfo(destA).Length);
            Assert.Equal(2, new FileInfo(destB).Length);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static string TempFile(string extension, byte[] content)
    {
        var path = Path.Combine(Path.GetTempPath(), $"deemix-audit-{Guid.NewGuid():N}{extension}");
        File.WriteAllBytes(path, content);
        return path;
    }

    private static void DeleteQuiet(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }
}
