using System.Text.RegularExpressions;

namespace ClipShelf.Core.Files;

public static partial class ItemName
{
    private const int MaxLength = 100;

    public static string? GetError(string name)
    {
        var trimmed = name.Trim();

        if (trimmed.Length == 0)
            return Texts.NameMissing;

        if (trimmed.Length > MaxLength)
            return Texts.NameTooLong.With(MaxLength);

        if (trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return Texts.NameInvalid;

        if (trimmed.EndsWith('.'))
            return Texts.NameEndsWithDot;

        return ReservedNameRegex().IsMatch(trimmed) ? Texts.NameReserved : null;
    }

    [GeneratedRegex(@"^(CON|PRN|AUX|NUL|COM\d|LPT\d)\s*(\..*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReservedNameRegex();
}
