namespace ClipShelf.Core;

public static class InboxScanner
{
    public static IReadOnlyList<Recording> Scan(string libraryFolder, string inboxFolderName) =>
        new DirectoryInfo(libraryFolder)
            .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = false })
            .SelectMany(game => MediaFiles.FindRecordings(Path.Combine(game.FullName, inboxFolderName), game.Name))
            .OrderByDescending(r => r.RecordedAt)
            .ThenBy(r => r.FullPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
