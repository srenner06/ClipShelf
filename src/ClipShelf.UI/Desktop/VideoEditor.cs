namespace ClipShelf.UI.Desktop;

public sealed record VideoEditor(string Name, string Path)
{
    public bool IsDaVinciResolve => Name.Contains("DaVinci Resolve", StringComparison.OrdinalIgnoreCase);
}
