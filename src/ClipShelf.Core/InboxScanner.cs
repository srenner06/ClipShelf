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

    public static bool IsBeingWritten(Recording recording)
    {
        try
        {
            using var stream = new FileStream(recording.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            return false;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
        {
            return false;
        }
        catch (IOException)
        {
            return true;
        }
    }
}
