namespace ClipShelf.Core;

public sealed record Project(
    string Game,
    string Name,
    string Folder,
    ImageFile? Cover,
    ProjectData Data,
    IReadOnlyList<ProjectVideo> Videos,
    IReadOnlyList<Recording> Footage,
    DateTime LastUsed,
    string? Error)
{
    public ProjectStatus Status
    {
        get
        {
            if (Videos.Count > 0 && Videos.All(v => v.Status == VideoStatus.Uploaded))
                return ProjectStatus.Uploaded;

            if (Data.State == ProjectState.OnHold)
                return ProjectStatus.OnHold;

            if (Videos.Count > 0 && Videos.All(v => v.Status != VideoStatus.Planned))
                return ProjectStatus.Exported;

            return Data.State == ProjectState.Editing || Videos.Any(v => v.Status != VideoStatus.Planned)
                ? ProjectStatus.Editing
                : ProjectStatus.ToDo;
        }
    }

    public ProjectStatus AutomaticStatus => (this with { Data = Data with { State = ProjectState.Automatic } }).Status;

    public bool IsOpen => Status is ProjectStatus.ToDo or ProjectStatus.Editing or ProjectStatus.Exported;

    public bool IsExporting => Videos.Any(v => v.IsExporting);

    public IReadOnlyList<string> ArchivedFootage => Data.ArchivedFootage
        .Where(p => !Footage.Any(c => string.Equals(c.FileName, Path.GetFileName(p), StringComparison.OrdinalIgnoreCase)))
        .ToArray();

    public ImageFile? Picture => Cover ?? Videos.Select(v => v.Thumbnail).FirstOrDefault(t => t is not null);
}
