using System.Text.RegularExpressions;
using ClipShelf.Core.Files;

namespace ClipShelf.Core.Clips;

public static partial class GameNameFinder
{
    private static readonly HashSet<string> RecorderWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "replay", "replays", "recording", "recordings", "record", "clip", "clips", "capture", "captures", "video", "videos",
        "desktop", "obs", "aufnahme", "aufnahmen", "bildschirmaufnahme", "bildschirmaufnahmen",
        "unknown", "unbekannt",
    };

    private static readonly HashSet<string> TrailingRecorderWords = new(StringComparer.OrdinalIgnoreCase) { "replay", "recording" };

    public static string? Find(string fileName, IReadOnlyList<string> games)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        var date = DateRegex().Match(name);
        if (!date.Success)
            return FindMentionedGame(name, games);

        var title = CleanTitle(name.Substring(0, date.Index));
        if (title.Length == 0)
            return FindMentionedGame(name.Substring(date.Index + date.Length), games);

        return games.FirstOrDefault(g => GetLettersAndDigits(g) == GetLettersAndDigits(title))
            ?? (title.Any(char.IsLetter) && ItemName.GetError(title) is null ? title : null);
    }

    internal static string FindByFolder(string folderName, IReadOnlyList<string> games)
    {
        if (IsRecorderFolder(folderName))
            return "";

        return games.FirstOrDefault(g => GetLettersAndDigits(g) == GetLettersAndDigits(folderName)) ?? folderName;
    }

    internal static bool IsRecorderFolder(string folderName) =>
        folderName.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(RecorderWords.Contains);

    private static string CleanTitle(string text)
    {
        var parts = SymbolRegex().Replace(text, "").Replace('_', ' ')
            .Split(" - ")
            .Select(p => p.Trim(' ', '-', '.', ',', '(', '['))
            .Where(p => p.Length > 0 && !p.Split(' ').All(RecorderWords.Contains));
        var words = string.Join(" - ", parts).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        while (words.Count > 1 && TrailingRecorderWords.Contains(words.Last()))
            words.RemoveAt(words.Count - 1);

        return string.Join(' ', words);
    }

    private static string? FindMentionedGame(string text, IReadOnlyList<string> games)
    {
        var words = $" {GetWords(text)} ";
        return games
            .Where(g => g.Any(char.IsLetter) && words.Contains($" {GetWords(g)} ", StringComparison.Ordinal))
            .MaxBy(g => g.Length);
    }

    private static string GetWords(string text) => SeparatorRegex().Replace(text.Replace("'", "").ToUpperInvariant(), " ").Trim();

    private static string GetLettersAndDigits(string text) => string.Concat(text.Where(char.IsLetterOrDigit)).ToUpperInvariant();

    [GeneratedRegex(@"(?<!\d)(?:20\d\d(?<separator>[-._ ]?)(?:0[1-9]|1[0-2])\k<separator>(?:0[1-9]|[12]\d|3[01])(?:\d{4}|\d{6})?|(?:0?[1-9]|[12]\d|3[01])(?<separator>[-._])(?:0?[1-9]|[12]\d|3[01])\k<separator>20\d\d)(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex DateRegex();

    [GeneratedRegex("[™®©]")]
    private static partial Regex SymbolRegex();

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex SeparatorRegex();
}
