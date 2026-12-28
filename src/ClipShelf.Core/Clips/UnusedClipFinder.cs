using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Clips;

public static class UnusedClipFinder
{
    public static IReadOnlyList<Recording> FindInGameFolder(ClipShelfSettings settings, string game)
    {
        var folderName = settings.UnusedFolderName;
        var isOwnFolder = ItemName.GetError(folderName) is null
            && !IsSameName(folderName, settings.InboxFolderName)
            && !IsSameName(folderName, settings.ProjectsFolderName);
        return isOwnFolder ? MediaFiles.FindRecordings(Path.Combine(GameLibrary.GetFolder(settings, game), folderName), game) : [];
    }

    public static IReadOnlyList<Recording> FindInArchive(ClipShelfSettings settings, string game)
    {
        if (!settings.ShowsUnusedInArchive || settings.ArchiveFolder is not { } archiveFolder || SettingsValidator.GetArchiveFolderError(settings) is not null)
            return [];

        if (FolderCheck.FindReachable([archiveFolder]).Count == 0)
            return settings.UnusedClips == UnusedClips.Archive ? throw new SortException(Texts.UnusedNotReached.With(archiveFolder)) : [];

        var clips = MediaFiles.FindRecordings(Path.Combine(archiveFolder, game), game, includesSubfolders: false);
        if (clips.Count == 0)
            return clips;

        var usedClips = FootageArchive.FindArchivedPaths(settings).Select(GetNameInArchive).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return clips.Where(c => !usedClips.Contains(GetNameInArchive(c.FullPath))).ToArray();
    }

    // The archive can be reached through a drive letter or a network path, so full paths may differ for the same file.
    private static string GetNameInArchive(string path) => Path.Join(Path.GetFileName(Path.GetDirectoryName(path)), Path.GetFileName(path));

    private static bool IsSameName(string first, string second) => string.Equals(first.Trim(), second.Trim(), StringComparison.OrdinalIgnoreCase);
}
