using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Clips;

public sealed record RecordingFolderSummary(bool IsReachable, bool CanWrite, int Clips, int Projects)
{
    public static RecordingFolderSummary Load(ClipShelfSettings settings, string folder)
    {
        if (FolderCheck.FindReachable([folder]).Count == 0)
            return new RecordingFolderSummary(IsReachable: false, CanWrite: false, 0, 0);

        return new RecordingFolderSummary(
            IsReachable: true,
            FolderCheck.CanWrite(folder),
            InboxScanner.ScanRecordingFolder(settings, folder).Count,
            CountProjects(settings, folder));
    }

    private static int CountProjects(ClipShelfSettings settings, string folder)
    {
        var options = new EnumerationOptions { IgnoreInaccessible = true };
        try
        {
            return Directory.EnumerateDirectories(folder, "*", options)
                .Select(game => Path.Combine(game, settings.ProjectsFolderName))
                .Where(Directory.Exists)
                .Sum(projects => Directory.EnumerateDirectories(projects, "*", options).Count());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }
}
