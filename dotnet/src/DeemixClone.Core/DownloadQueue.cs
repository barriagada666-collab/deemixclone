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
    private int _processAsyncRunning;
    private int _generation;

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
        ArgumentNullException.ThrowIfNull(link);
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
        ArgumentNullException.ThrowIfNull(download);

        // REPAIR (A1): reclamar el ítem atómicamente bajo lock. Antes, la
        // búsqueda y el cambio de estado no eran atómicos y llamadas
        // concurrentes procesaban el mismo ítem varias veces.
        DownloadItem item;
        int generation;
        lock (_gate)
        {
            item = _items.FirstOrDefault(i => i.Status == DownloadStatus.Queued)
                ?? throw new InvalidOperationException("No hay elementos en cola.");
            item.Status = DownloadStatus.Downloading;
            item.Error = null;
            generation = _generation;
        }

        string? path = null;
        Exception? failure = null;
        try
        {
            path = download(item.Link);
        }
        catch (Exception ex)
        {
            failure = ex;
        }

        lock (_gate)
        {
            if (generation == _generation)
            {
                item.LocalPath = path;
                item.Error = failure?.Message;
                item.Status = failure is null ? DownloadStatus.Completed : DownloadStatus.Failed;
            }
        }

        return item;
    }

    /// <summary>
    /// Procesa todos los elementos en cola concurrentemente con un grado de paralelismo limitado.
    /// Devuelve los elementos procesados en el orden de finalización.
    /// Los elementos encolados durante el proceso quedan para la siguiente llamada.
    /// Si <paramref name="cancellationToken"/> se cancela, los elementos aún no iniciados
    /// vuelven a <see cref="DownloadStatus.Queued"/> y se lanza <see cref="OperationCanceledException"/>.
    /// </summary>
    public async Task<IReadOnlyList<DownloadItem>> ProcessAsync(
        Func<ParsedLink, Task<string>> downloadAsync,
        int maxDegreeOfParallelism,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(downloadAsync);

        // REPAIR (A2): una sola ejecución concurrente de ProcessAsync por instancia.
        if (Interlocked.CompareExchange(ref _processAsyncRunning, 1, 0) != 0)
            throw new InvalidOperationException("Ya hay un procesamiento en curso.");

        try
        {
            List<DownloadItem> pending;
            int generation;
            lock (_gate)
            {
                pending = _items.Where(i => i.Status == DownloadStatus.Queued).ToList();
                if (pending.Count == 0)
                {
                    throw new InvalidOperationException("No hay elementos en cola.");
                }

                // REPAIR (A2): reclamar (`Downloading`) en el mismo lock del
                // snapshot. Antes el estado cambiaba tras esperar el
                // semáforo, y una segunda llamada reprocesaba los ítems en espera.
                foreach (var item in pending)
                {
                    item.Status = DownloadStatus.Downloading;
                    item.Error = null;
                }
                generation = _generation;
            }

            var effectiveMaxDegree = maxDegreeOfParallelism > 0 ? maxDegreeOfParallelism : _defaultMaxDegreeOfParallelism;
            using var semaphore = new SemaphoreSlim(effectiveMaxDegree);
            var results = new List<DownloadItem>(pending.Count);

            await Task.WhenAll(pending.Select(async item =>
            {
                var acquired = false;
                try
                {
                    await semaphore.WaitAsync(cancellationToken);
                    acquired = true;
                    cancellationToken.ThrowIfCancellationRequested();

                    var path = await downloadAsync(item.Link);

                    lock (_gate)
                    {
                        // M7: ruta y estado se asignan en un solo bloque.
                        item.LocalPath = path;
                        item.Status = DownloadStatus.Completed;
                        if (generation == _generation)
                        {
                            results.Add(item);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    // REPAIR (A4): lo no iniciado vuelve a Queued; lo ya
                    // iniciado queda como estaba (su delegado no recibe token).
                    lock (_gate)
                    {
                        if (item.LocalPath is null && item.Status == DownloadStatus.Downloading)
                        {
                            item.Status = DownloadStatus.Queued;
                        }
                    }
                    throw;
                }
                catch (Exception ex)
                {
                    lock (_gate)
                    {
                        item.Error = ex.Message;
                        item.Status = DownloadStatus.Failed;
                        if (generation == _generation)
                        {
                            results.Add(item);
                        }
                    }
                }
                finally
                {
                    if (acquired)
                    {
                        semaphore.Release();
                    }
                }
            }));

            return results;
        }
        finally
        {
            Interlocked.Exchange(ref _processAsyncRunning, 0);
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            // M7: invalida los resultados de cualquier proceso en curso; sus
            // ítems huérfanos ya no se reportan como resultados de esta cola.
            _generation++;
            _items.Clear();
        }
    }
}
