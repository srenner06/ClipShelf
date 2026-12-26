using System.Text.RegularExpressions;

namespace ClipShelf.Core;

public static partial class VideoName
{
    private const int MaxLength = 100;

    public static string? GetError(string name)
    {
        var trimmed = name.Trim();

        if (trimmed.Length == 0)
            return "Enter a name.";

        if (trimmed.Length > MaxLength)
            return $"Use at most {MaxLength} characters.";

        if (trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return "A name can't contain \\ / : * ? \" < > |";

        if (trimmed.EndsWith('.'))
            return "A name can't end with a dot.";

        return ReservedNameRegex().IsMatch(trimmed) ? "Windows reserves this name." : null;
    }

    [GeneratedRegex(@"^(CON|PRN|AUX|NUL|COM\d|LPT\d)\s*(\..*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReservedNameRegex();
}
