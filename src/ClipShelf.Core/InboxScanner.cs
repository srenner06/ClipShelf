using System.Globalization;

namespace ClipShelf.Core;

public static class InboxScanner
{
    private const string ObsDateFormat = "yyyy-MM-dd HH-mm-ss";

    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".mov", ".flv", ".ts", ".m4v", ".avi", ".webm",
    };

    public static IReadOnlyList<Recording> Scan(string libraryFolder, string inboxFolderName)
    {
        var topLevel = new EnumerationOptions { IgnoreInaccessible = false };
        var withSubfolders = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true };

        var recordings = new List<Recording>();
        foreach (var game in new DirectoryInfo(libraryFolder).EnumerateDirectories("*", topLevel))
        {
            var inbox = new DirectoryInfo(Path.Combine(game.FullName, inboxFolderName));
            if (!inbox.Exists)
                continue;

            recordings.AddRange(inbox.EnumerateFiles("*", withSubfolders)
                .Where(file => VideoExtensions.Contains(file.Extension))
                .Select(file => new Recording(file.FullName, game.Name, GetRecordedAt(file), file.Length)));
        }

        return recordings
            .OrderByDescending(r => r.RecordedAt)
            .ThenBy(r => r.FullPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static DateTime GetRecordedAt(FileInfo file)
    {
        var name = Path.GetFileNameWithoutExtension(file.Name);
        return name.Length >= ObsDateFormat.Length
            && DateTime.TryParseExact(name.Substring(name.Length - ObsDateFormat.Length), ObsDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date
                : file.LastWriteTime;
    }
}
