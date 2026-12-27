using ClipShelf.Core.Updates;

namespace ClipShelf.UI;

public static class ReleaseNotes
{
    public static IReadOnlyList<ChangelogEntry> Entries { get; } = Load();

    private static IReadOnlyList<ChangelogEntry> Load()
    {
        using var stream = typeof(ReleaseNotes).Assembly.GetManifestResourceStream("CHANGELOG.md")!;
        using var reader = new StreamReader(stream);
        return Changelog.Parse(reader.ReadToEnd());
    }
}
