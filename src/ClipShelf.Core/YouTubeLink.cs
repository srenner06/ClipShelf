namespace ClipShelf.Core;

public static class YouTubeLink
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

    private static bool IsYouTube(string host) =>
        host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase)
        || host.Equals("youtube.com", StringComparison.OrdinalIgnoreCase)
        || host.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase);
}
