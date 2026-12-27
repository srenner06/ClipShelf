using ClipShelf.Core.Files;

namespace ClipShelf.Core.Clips;

public static class InboxScanner
{
    public static IReadOnlyList<Recording> Scan(string libraryFolder, string inboxFolderName) =>
        new DirectoryInfo(libraryFolder)
            .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = false })
            .SelectMany(game => FindClips(game.FullName, game.Name, inboxFolderName))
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
