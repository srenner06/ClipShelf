using System.Text.RegularExpressions;

namespace ClipShelf.Core.YouTube;

public static partial class YouTubeLink
{
    public static Uri? Parse(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0)
            return null;

        var address = trimmed.Contains("://", StringComparison.Ordinal) ? trimmed : "https://" + trimmed;
        return Uri.TryCreate(address, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && IsYouTube(uri.Host)
            && uri.AbsolutePath.Length > 1
                ? uri
                : null;
    }

    public static string? GetVideoId(Uri link)
    {
        var address = link.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase) ? "/v" + link.AbsolutePath : link.PathAndQuery;
        var match = VideoIdPattern().Match(address);
        return match.Success ? match.Groups["id"].Value : null;
    }

    [GeneratedRegex(@"^/(?:watch/?\?(?:.*&)?v=|(?:v|shorts|live|embed|video)/)(?<id>[A-Za-z0-9_-]{11})(?![A-Za-z0-9_-])")]
    private static partial Regex VideoIdPattern();

    private static bool IsYouTube(string host) =>
        host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase)
        || host.Equals("youtube.com", StringComparison.OrdinalIgnoreCase)
        || host.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase);
}
