using ClipShelf.Core.Files;

namespace ClipShelf.Core.Clips;

public sealed record SortedClip(Guid Batch, string OriginalPath, string CurrentPath, IReadOnlyList<string> CreatedFolders, bool IsRecycled = false, Transfer? Transfer = null, string? MomentsFolder = null)
{
    public string FileName => Path.GetFileName(OriginalPath);
}
