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
}
