using System.Globalization;

namespace ClipShelf.UI;

internal static class Format
{
    public static string FileSize(long bytes) => bytes switch
    {
        >= 1L << 30 => string.Create(CultureInfo.CurrentCulture, $"{bytes / (double)(1L << 30):0.0} GB"),
        >= 1L << 20 => string.Create(CultureInfo.CurrentCulture, $"{bytes / (double)(1L << 20):0} MB"),
        _ => string.Create(CultureInfo.CurrentCulture, $"{Math.Ceiling(bytes / 1024d):0} KB"),
    };

    public static string Time(TimeSpan time) => time.ToString(time.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss", CultureInfo.InvariantCulture);

    public static string Count(int count, string singular) => $"{count} {singular}{(count == 1 ? "" : "s")}";

    public static string FolderError(Exception exception) => exception switch
    {
        DirectoryNotFoundException => "It may have been moved or renamed, or its drive is not connected.",
        UnauthorizedAccessException => "You don't have permission to open it. Check the folder's permissions or choose another one.",
        _ => exception.Message,
    };
}
