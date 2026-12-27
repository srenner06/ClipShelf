using System.Globalization;
using ClipShelf.Core.Clips;

namespace ClipShelf.Core.Files;

public static class MediaFiles
{
    private const string ObsDateFormat = "yyyy-MM-dd HH-mm-ss";

    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".mov", ".flv", ".ts", ".m4v", ".avi", ".webm",
    };

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp",
    };

    public static string VideoPattern => string.Join(';', VideoExtensions.Select(e => "*" + e));

    public static bool IsVideo(FileInfo file) => VideoExtensions.Contains(file.Extension);

    public static bool IsImage(FileInfo file) => ImageExtensions.Contains(file.Extension);

    public static IReadOnlyList<Recording> FindRecordings(string folder, string game, bool includesSubfolders = true)
    {
        var directory = new DirectoryInfo(folder);
        if (!directory.Exists)
            return [];

        return directory
            .EnumerateFiles("*", new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = includesSubfolders })
            .Where(IsVideo)
            .Select(file => ToRecording(file, game))
            .OrderByDescending(r => r.RecordedAt)
            .ThenBy(r => r.FullPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static Recording ToRecording(FileInfo file, string game) => new(file.FullName, game, GetRecordedAt(file), file.Length);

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

    private static DateTime GetRecordedAt(FileInfo file)
    {
        var name = Path.GetFileNameWithoutExtension(file.Name);
        return name.Length >= ObsDateFormat.Length
            && DateTime.TryParseExact(name.Substring(name.Length - ObsDateFormat.Length), ObsDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date
                : file.LastWriteTime;
    }
}
