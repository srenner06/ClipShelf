namespace ClipShelf.Core;

public sealed record GameSpace(string Name, ImageFile? Cover, IReadOnlyList<ProjectSpace> Projects, long NewRecordings, long UnusedClips, long Total)
{
    public long Footage => Projects.Sum(p => p.Footage);

    public long Videos => Projects.Sum(p => p.Videos);

    public long OtherFiles => Math.Max(0, Total - NewRecordings - Footage - Videos - UnusedClips);
}
