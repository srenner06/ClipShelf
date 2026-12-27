using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Clips;

public static class InboxScanner
{
    public static IReadOnlyList<Recording> Scan(ClipShelfSettings settings)
    {
        var library = settings.LibraryFolder ?? throw new SortException(Texts.ChooseLibraryFirst);
        var clips = ScanLibrary(library, settings.InboxFolderName, settings.ProjectsFolderName);
        if (settings.RecordingFolders.Count == 0)
            return clips;

        return FolderCheck.FindReachable(settings.RecordingFolders)
            .SelectMany(folder => ScanRecordingFolder(settings, folder))
            .Concat(clips)
            .DistinctBy(r => r.FullPath, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(r => r.RecordedAt)
            .ThenBy(r => r.FullPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static IReadOnlyList<Recording> ScanRecordingFolder(ClipShelfSettings settings, string folder)
    {
        var otherFolders = settings.ClipFolders
            .Append(settings.ArchiveFolder)
            .OfType<string>()
            .Where(f => f != folder && SettingsValidator.IsSameOrInside(f, folder))
            .ToArray();
        try
        {
            var games = settings.LibraryFolder is null ? [] : GameLibrary.GetNames(settings).ToArray();
            return new DirectoryInfo(folder)
                .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = true })
                .SelectMany(game => FindClips(game.FullName, GameNameFinder.FindByFolder(game.Name, games), settings.InboxFolderName))
                .Concat(FindClipsWithoutGame(folder))
                .Where(r => !otherFolders.Any(f => SettingsValidator.IsSameOrInside(r.FullPath, f)))
                .ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    public static IReadOnlyList<Recording> ScanLibrary(string libraryFolder, string inboxFolderName, string projectsFolderName) =>
        new DirectoryInfo(libraryFolder)
            .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = false })
            .SelectMany(game => FindClips(game.FullName, GameLibrary.IsGameFolder(game, projectsFolderName) ? game.Name : "", inboxFolderName))
            .Concat(FindClipsWithoutGame(libraryFolder))
            .OrderByDescending(r => r.RecordedAt)
            .ThenBy(r => r.FullPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static IReadOnlyList<Recording> FindClips(string gameFolder, string game, string inboxFolderName) =>
        MediaFiles.FindRecordings(Path.Combine(gameFolder, inboxFolderName), game)
            .Concat(MediaFiles.FindRecordings(gameFolder, game, includesSubfolders: false))
            .ToArray();

    public static IReadOnlyList<Recording> FindClipsWithoutGame(string libraryFolder) =>
        MediaFiles.FindRecordings(libraryFolder, "", includesSubfolders: false);
}
