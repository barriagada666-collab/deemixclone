namespace DeemixClone.Core;

/// <summary>
/// Cola de descargas con transiciones de estado explícitas.
/// La descarga real se inyecta como delegado asíncrono para permitir pruebas sin red.
/// </summary>
public sealed class DownloadQueue
{
    private readonly List<DownloadItem> _items = [];
    private readonly object _gate = new();
    private readonly int _defaultMaxDegreeOfParallelism;

    public DownloadQueue(int maxDegreeOfParallelism = 4)
    {
        _defaultMaxDegreeOfParallelism = Math.Max(1, maxDegreeOfParallelism);
    }

    public IReadOnlyList<DownloadItem> Items
    {
        get
        {
            lock (_gate)
            {
                return [.. _items];
            }
        }
    }

    public DownloadItem Enqueue(ParsedLink link)
    {
        var item = new DownloadItem(link);
        lock (_gate)
        {
            _items.Add(item);
        }
        return item;
    }

    /// <summary>
    /// Ejecuta el delegado de descarga sobre el primer elemento en cola.
    /// Devuelve el elemento procesado o lanza si no hay elementos en cola.
    /// </summary>
    public DownloadItem ProcessOne(Func<ParsedLink, string> download)
    {
        var item = _items.FirstOrDefault(i => i.Status == DownloadStatus.Queued)
            ?? throw new InvalidOperationException("No hay elementos en cola.");

        item.Status = DownloadStatus.Downloading;
        try
        {
            item.LocalPath = download(item.Link);
            item.Status = DownloadStatus.Completed;
        }
        catch (Exception ex)
        {
            item.Error = ex.Message;
            item.Status = DownloadStatus.Failed;
        }

        return item;
    }

    /// <summary>
    /// Procesa todos los elementos en cola concurrentemente con un grado de paralelismo limitado.
    /// Devuelve los elementos procesados en el orden de finalización.
    /// </summary>
    public async Task<IReadOnlyList<DownloadItem>> ProcessAsync(Func<ParsedLink, Task<string>> downloadAsync, int maxDegreeOfParallelism)
    {
        List<DownloadItem> pending;
        lock (_gate)
        {
            pending = _items.Where(i => i.Status == DownloadStatus.Queued).ToList();
            if (pending.Count == 0)
            {
                throw new InvalidOperationException("No hay elementos en cola.");
            }
        }

        var effectiveMaxDegree = maxDegreeOfParallelism > 0 ? maxDegreeOfParallelism : _defaultMaxDegreeOfParallelism;
        using var semaphore = new SemaphoreSlim(effectiveMaxDegree);
        var results = new List<DownloadItem>(pending.Count);
        await Task.WhenAll(pending.Select(async item =>
        {
            await semaphore.WaitAsync();
            try
            {
                lock (_gate)
                {
                    item.Status = DownloadStatus.Downloading;
                    item.Error = null;
                }

                item.LocalPath = await downloadAsync(item.Link);

                lock (_gate)
                {
                    item.Status = DownloadStatus.Completed;
                }

                lock (_gate)
                {
                    results.Add(item);
                }
            }
            catch (Exception ex)
            {
                lock (_gate)
                {
                    item.Error = ex.Message;
                    item.Status = DownloadStatus.Failed;
                    results.Add(item);
                }
            }
            finally
            {
                semaphore.Release();
            }
        }));

        return results;
    }

    public void Clear()
    {
        lock (_gate)
        {
            _items.Clear();
        }
    }
}
