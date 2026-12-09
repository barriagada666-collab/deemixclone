using DeemixClone.Core;
using Xunit;

namespace DeemixClone.Core.Tests;

public sealed class DownloadQueueParallelTests
{
    [Fact]
    public async Task Cola_ProcesaTodosLosPendientesEnParalelo()
    {
        var queue = new DownloadQueue();
        var first = queue.Enqueue(LinkParser.Parse("C:/music/a.mp3"));
        var second = queue.Enqueue(LinkParser.Parse("https://www.deezer.com/track/1"));

        var results = await queue.ProcessAsync(
            _ => Task.FromResult("C:/salida/a.mp3"),
            maxDegreeOfParallelism: 4);

        Assert.Equal(2, results.Count);
        Assert.Equal(DownloadStatus.Completed, first.Status);
        Assert.Equal(DownloadStatus.Completed, second.Status);
        Assert.Equal("C:/salida/a.mp3", first.LocalPath);
    }

    [Fact]
    public async Task Cola_ProcesaEnParaleloRespetandoLimiteDeHilos()
    {
        var queue = new DownloadQueue(2);
        for (var i = 0; i < 3; i++)
        {
            queue.Enqueue(LinkParser.Parse($"C:/music/t{i}.mp3"));
        }

        var active = 0;
        var maxObserved = 0;
        var gateLock = new object();

        var results = await queue.ProcessAsync(
            async _ =>
            {
                var current = Interlocked.Increment(ref active);
                lock (gateLock)
                {
                    if (current > maxObserved) maxObserved = current;
                }

                await Task.Delay(200);
                Interlocked.Decrement(ref active);
                return "ok";
            },
            maxDegreeOfParallelism: 2);

        Assert.Equal(3, results.Count);
        Assert.True(maxObserved <= 2, $"Concurrencia detectada: {maxObserved}");
    }

    [Fact]
    public async Task Cola_MarcaFalloSinBloquearLosDemasTrabajos()
    {
        var queue = new DownloadQueue();
        var failing = queue.Enqueue(LinkParser.Parse("https://open.spotify.com/track/4uLU6hMCjMI75M1A2tKUQC"));
        var ok = queue.Enqueue(LinkParser.Parse("C:/music/ok.mp3"));

        var results = await queue.ProcessAsync(
            link =>
            {
                if (link.Source == LinkSource.Spotify)
                {
                    throw new InvalidOperationException("fallo simulado");
                }
                return Task.FromResult("C:/salida/ok.mp3");
            },
            maxDegreeOfParallelism: 2);

        Assert.Equal(2, results.Count);
        Assert.Equal(DownloadStatus.Failed, failing.Status);
        Assert.Equal("fallo simulado", failing.Error);
        Assert.Equal(DownloadStatus.Completed, ok.Status);
    }

    [Fact]
    public async Task Cola_SinPendientesLanzaExcepcion()
    {
        var queue = new DownloadQueue();
        await Assert.ThrowsAsync<InvalidOperationException>(() => queue.ProcessAsync(_ => Task.FromResult("x"), maxDegreeOfParallelism: 2));
    }
}
