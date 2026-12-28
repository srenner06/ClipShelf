using System.Text.Json;
using System.Text.Json.Serialization;
using ClipShelf.Core.Clips;
using ClipShelf.Core.Library;

namespace ClipShelf.Core.Settings;

public sealed record ClipShelfSettings
{
    public static ClipShelfSettings FirstStart { get; } = new() { Theme = AppTheme.System };

    public string? LibraryFolder { get; init; }

    public FolderList RecordingFolders { get; init; } = new();

    [JsonIgnore]
    public IReadOnlyList<string> ClipFolders => RecordingFolders.Prepend(LibraryFolder).OfType<string>().ToArray();

    public string? Language { get; init; }

    // Settings saved before 1.3.0 have no theme, and those users only know ClipShelf in dark.
    public AppTheme Theme { get; init; } = AppTheme.Dark;

    public string InboxFolderName { get; init; } = "Raw";

    public string ProjectsFolderName { get; init; } = "Projects";

    public string FootageFolderName { get; init; } = "Footage";

    public string UnusedFolderName { get; init; } = "Unused";

    public UnusedClips UnusedClips { get; init; } = UnusedClips.GameFolder;

    public bool ShowsUnusedInArchive { get; init; } = true;

    public bool DeletesPermanently { get; init; }

    public bool AsksBeforeRecyclingClips { get; init; } = true;

    public string? ArchiveFolder { get; init; }

    public string? VideoEditorPath { get; init; }

    public LibrarySort LibrarySort { get; init; } = LibrarySort.LastUsed;

    public bool ShowsPlaybackTip { get; init; } = true;

    public bool ChecksForUpdates { get; init; } = true;

    public string? LastVersion { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Other { get; init; }

    public ClipShelfSettings Normalize(ClipShelfSettings previous) => this with
    {
        InboxFolderName = InboxFolderName.Trim(),
        ProjectsFolderName = ProjectsFolderName.Trim(),
        FootageFolderName = FootageFolderName.Trim(),
        UnusedFolderName = UnusedClips == UnusedClips.GameFolder ? UnusedFolderName.Trim() : previous.UnusedFolderName,
    };
}
