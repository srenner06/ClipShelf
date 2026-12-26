namespace ClipShelf.Core;

public sealed record SortedClip(string OriginalPath, string CurrentPath, IReadOnlyList<string> CreatedFolders, bool IsRecycled)
{
    public string FileName => Path.GetFileName(OriginalPath);
}
