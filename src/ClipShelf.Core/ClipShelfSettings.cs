namespace ClipShelf.Core;

public sealed record ClipShelfSettings
{
    public string? LibraryFolder { get; init; }

    public string InboxFolderName { get; init; } = "Raw";

    public string ProjectsFolderName { get; init; } = "Projects";

    public string FootageFolderName { get; init; } = "Footage";

    public string UnusedFolderName { get; init; } = "Unused";

    public UnusedClips UnusedClips { get; init; } = UnusedClips.GameFolder;

    public string? OtherUnusedFolder { get; init; }

    public string? ArchiveFolder { get; init; }

    public string? VideoEditorPath { get; init; }

    public LibrarySort LibrarySort { get; init; } = LibrarySort.LastUsed;
}
