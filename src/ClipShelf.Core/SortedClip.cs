namespace ClipShelf.Core;

public sealed record SortedClip(Guid Batch, string OriginalPath, string CurrentPath, IReadOnlyList<string> CreatedFolders, bool IsRecycled = false, Transfer? Transfer = null)
{
    public string FileName => Path.GetFileName(OriginalPath);
}
