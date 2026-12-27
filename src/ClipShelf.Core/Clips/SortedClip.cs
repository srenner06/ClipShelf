using ClipShelf.Core.Files;
using ClipShelf.Core.Moments;

namespace ClipShelf.Core.Clips;

public sealed record SortedClip(Guid Batch, string OriginalPath, string CurrentPath, IReadOnlyList<string> CreatedFolders, bool IsRecycled = false, Transfer? Transfer = null, MomentMove? Moments = null)
{
    public string FileName => Path.GetFileName(OriginalPath);
}
