namespace DeemixClone.Core;

/// <summary>
/// Cola de descargas con transiciones de estado explícitas.
/// La descarga real se inyecta como delegado para permitir pruebas sin red.
/// </summary>
public sealed class DownloadQueue
{
    private readonly List<DownloadItem> _items = [];

    public IReadOnlyList<DownloadItem> Items => _items;

    public DownloadItem Enqueue(ParsedLink link)
    {
        var item = new DownloadItem(link);
        _items.Add(item);
        return item;
    }

    /// <summary>
    /// Ejecuta el delegado de descarga sobre el primer elemento en cola.
    /// Devuelve la ruta local resultante o lanza si el delegado falla.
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

    public void Clear() => _items.Clear();
}
