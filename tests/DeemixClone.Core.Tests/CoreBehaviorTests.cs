using DeemixClone.Core;
using Xunit;

namespace DeemixClone.Core.Tests;

public sealed class CoreBehaviorTests
{
    [Fact]
    public void Cola_ProcesaElementosEnOrdenYRegistraExito()
    {
        var queue = new DownloadQueue();
        var first = queue.Enqueue(LinkParser.Parse("C:/music/a.mp3"));
        var second = queue.Enqueue(LinkParser.Parse("https://www.deezer.com/track/1"));

        var processed = queue.ProcessOne(_ => "C:/salida/a.mp3");

        Assert.Same(first, processed);
        Assert.Equal(DownloadStatus.Completed, processed.Status);
        Assert.Equal("C:/salida/a.mp3", processed.LocalPath);
        Assert.Equal(DownloadStatus.Queued, second.Status);
    }

    [Fact]
    public void Cola_MarcaFalloCuandoElDelegadoLanza()
    {
        var queue = new DownloadQueue();
        var item = queue.Enqueue(LinkParser.Parse("https://open.spotify.com/track/abc"));

        var processed = queue.ProcessOne(_ => throw new InvalidOperationException("sin red"));

        Assert.Equal(DownloadStatus.Failed, processed.Status);
        Assert.Equal("sin red", processed.Error);
    }

    [Fact]
    public void Catalogo_BuscaPorTituloArtistaYAlbum()
    {
        Assert.Single(LocalCatalog.Search("M83"));
        Assert.Equal(3, LocalCatalog.Search(" ").Count);
        Assert.Empty(LocalCatalog.Search("inexistente"));
    }

    [Fact]
    public void Tagger_EscribeYLeeId3v1()
    {
        var temp = Path.Combine(Path.GetTempPath(), $"deemix-{Guid.NewGuid():N}.mp3");
        try
        {
            File.WriteAllBytes(temp, [1, 2, 3, 4]);
            var track = new Track("x", "Mi tema", "Mi artista", "Mi album", 1, string.Empty);

            MetadataTagger.WriteId3v1(temp, track);

            Assert.True(MetadataTagger.HasId3v1(temp));
            var tag = MetadataTagger.ReadId3v1(temp);
            Assert.NotNull(tag);
            Assert.Equal("Mi tema", tag.Value.Title);
            Assert.Equal("Mi artista", tag.Value.Artist);
            Assert.Equal("Mi album", tag.Value.Album);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    [Fact]
    public void Tagger_ReemplazaTagExistenteSinDuplicarlo()
    {
        var temp = Path.Combine(Path.GetTempPath(), $"deemix-{Guid.NewGuid():N}.mp3");
        try
        {
            File.WriteAllBytes(temp, [1, 2, 3]);
            MetadataTagger.WriteId3v1(temp, new Track("1", "Uno", "A", "B", 0, string.Empty));
            MetadataTagger.WriteId3v1(temp, new Track("2", "Dos", "C", "D", 0, string.Empty));

            var tag = MetadataTagger.ReadId3v1(temp);
            Assert.NotNull(tag);
            Assert.Equal("Dos", tag.Value.Title);
            Assert.Equal(131, new FileInfo(temp).Length);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
