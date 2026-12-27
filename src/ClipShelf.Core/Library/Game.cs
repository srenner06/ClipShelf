using ClipShelf.Core.Covers;

namespace ClipShelf.Core.Library;

public sealed record Game(
    string Name,
    string Folder,
    int UnsortedClips,
    int Projects,
    int OpenProjects,
    bool IsSetUp,
    DateTime LastUsed,
    ImageFile? Cover = null);
