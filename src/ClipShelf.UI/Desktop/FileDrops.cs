namespace ClipShelf.UI.Desktop;

public sealed class FileDrops
{
    public event Action<string, IReadOnlyList<string>>? Dropped;

    public void Report(string zoneId, IReadOnlyList<string> paths) => Dropped?.Invoke(zoneId, paths);
}
