namespace ClipShelf.Core.Clips;

public sealed record UndoneClip(string OriginalPath, bool IsBack, bool IsCopy = false)
{
    public string FileName => Path.GetFileName(OriginalPath);
}
