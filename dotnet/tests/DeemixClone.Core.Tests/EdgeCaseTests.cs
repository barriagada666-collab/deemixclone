using DeemixClone.Core;
using Xunit;

namespace DeemixClone.Core.Tests;

public sealed class EdgeCaseTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("USUM7192212")]
    [InlineData("https://www.deezer.com/track/abc")]
    [InlineData("https://youtu.be/short")]
    [InlineData("ftp://servidor/archivo.mp3")]
    public void Parse_EntradasNoReconocidasDevuelvenUnknown(string? input)
    {
        var result = LinkParser.Parse(input);
        Assert.Equal(LinkSource.Unknown, result.Source);
        Assert.Equal(LinkType.Unknown, result.Type);
    }

    [Theory]
    [InlineData("https://www.deezer.com/fr/track/987?utm=1", "987")]
    [InlineData("https://open.spotify.com/intl-es/album/4uLU6hMCjMI75M1A2tKUQC", "4uLU6hMCjMI75M1A2tKUQC")]
    [InlineData("https://music.apple.com/cl/album/x/12345?i=67890", "67890")]
    public void Parse_PrefijosYParametrosExtraenId(string input, string expectedId)
    {
        Assert.Equal(expectedId, LinkParser.Parse(input).Id);
    }

    [Fact]
    public void Parse_ExtensionEnMayusculasSeReconoceComoDirecto()
    {
        var result = LinkParser.Parse("C:/MUSICA/TEMA.FLAC");
        Assert.Equal(LinkSource.Direct, result.Source);
    }

    [Fact]
    public void Cola_ColaVaciaLanzaInvalidOperationException()
    {
        var queue = new DownloadQueue();
        Assert.Throws<InvalidOperationException>(() => queue.ProcessOne(_ => "x"));
    }

    [Fact]
    public void Cola_ClearEliminaElementos()
    {
        var queue = new DownloadQueue();
        queue.Enqueue(LinkParser.Parse("C:/a.mp3"));
        queue.Clear();
        Assert.Empty(queue.Items);
    }

    [Fact]
    public void Cola_ProcesaVariosElementosEnOrden()
    {
        var queue = new DownloadQueue();
        var first = queue.Enqueue(LinkParser.Parse("C:/a.mp3"));
        var second = queue.Enqueue(LinkParser.Parse("C:/b.mp3"));

        var firstResult = queue.ProcessOne(_ => "salida/a.mp3");
        var secondResult = queue.ProcessOne(_ => "salida/b.mp3");

        Assert.Same(first, firstResult);
        Assert.Same(second, secondResult);
        Assert.Equal(DownloadStatus.Completed, second.Status);
    }

    [Fact]
    public void Tagger_RechazaCamposMayoresA30Bytes()
    {
        var temp = Path.Combine(Path.GetTempPath(), $"deemix-{Guid.NewGuid():N}.mp3");
        try
        {
            File.WriteAllBytes(temp, [1]);
            var track = new Track("x", new string('A', 31), "Artista", "Album", 0, string.Empty);
            Assert.Throws<ArgumentException>(() => MetadataTagger.WriteId3v1(temp, track));
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    [Fact]
    public void Tagger_ArchivoInexistenteLanzaFileNotFound()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"no-existe-{Guid.NewGuid():N}.mp3");
        var track = new Track("x", "T", "A", "B", 0, string.Empty);
        Assert.Throws<FileNotFoundException>(() => MetadataTagger.WriteId3v1(missing, track));
        Assert.False(MetadataTagger.HasId3v1(missing));
        Assert.Null(MetadataTagger.ReadId3v1(missing));
    }

    [Fact]
    public void Tagger_AceptaExactamente30Bytes()
    {
        var temp = Path.Combine(Path.GetTempPath(), $"deemix-{Guid.NewGuid():N}.mp3");
        try
        {
            File.WriteAllBytes(temp, [1]);
            var title = new string('T', 30);
            MetadataTagger.WriteId3v1(temp, new Track("x", title, "A", "B", 0, string.Empty));
            var tag = MetadataTagger.ReadId3v1(temp);
            Assert.NotNull(tag);
            Assert.Equal(title, tag.Value.Title);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    [Fact]
    public void Catalogo_FindById()
    {
        Assert.NotNull(LocalCatalog.FindById("t1"));
        Assert.Null(LocalCatalog.FindById("no-existe"));
    }

    [Fact]
    public void DataPaths_CreaEstructuraYEscribeLogConFormatoUtc()
    {
        var root = Path.Combine(Path.GetTempPath(), $"deemix-paths-{Guid.NewGuid():N}");
        try
        {
            var data = DataPaths.GetUserDataDirectory(root);
            var downloads = DataPaths.GetDownloadsDirectory(root);
            var log = DataPaths.GetLogFile(root);

            Assert.True(Directory.Exists(data));
            Assert.True(Directory.Exists(downloads));
            Assert.False(File.Exists(log));

            DataPaths.AppendLog("mensaje de prueba", log);

            var content = File.ReadAllText(log);
            Assert.Contains("mensaje de prueba", content);
            Assert.Contains("+00:00", content);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void LocalFileDownloader_CopiaArchivoLocalYRechazaRemoto()
    {
        var root = Path.Combine(Path.GetTempPath(), $"deemix-dl-{Guid.NewGuid():N}");
        try
        {
            var source = Path.Combine(root, "origen.mp3");
            Directory.CreateDirectory(root);
            File.WriteAllBytes(source, [1, 2, 3]);
            var destDir = Path.Combine(root, "downloads");
            var link = LinkParser.Parse(source);

            var destination = LocalFileDownloader.Download(link, destDir);

            Assert.True(File.Exists(destination));
            Assert.Equal(3, new FileInfo(destination).Length);
            Assert.Throws<InvalidOperationException>(() =>
                LocalFileDownloader.Download(LinkParser.Parse("https://www.deezer.com/track/1"), destDir));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
