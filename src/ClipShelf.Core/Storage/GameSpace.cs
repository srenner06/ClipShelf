using ClipShelf.Core.Covers;

namespace ClipShelf.Core.Storage;

public sealed record GameSpace(string Name, ImageFile? Cover, IReadOnlyList<ProjectSpace> Projects, long NewRecordings, long Footage, long ArchivableFootage, long UnusedClips, long Total)
{
    public bool IsGame => Name.Length > 0;

    public long Videos => Projects.Sum(p => p.Videos);

    public long OtherFiles => Math.Max(0, Total - NewRecordings - Footage - Videos - UnusedClips);
}
