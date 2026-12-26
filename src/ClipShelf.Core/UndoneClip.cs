namespace ClipShelf.Core;

public sealed record UndoneClip(string OriginalPath, bool IsBack)
{
    public string FileName => Path.GetFileName(OriginalPath);
}
