namespace ClipShelf.Core.Updates;

public static class Changelog
{
    private const string EntryPrefix = "## ";

    public static IReadOnlyList<ChangelogEntry> Parse(string markdown)
    {
        var entries = new List<ChangelogEntry>();
        var notes = new List<string>();
        string? version = null;

        foreach (var line in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            if (!line.StartsWith(EntryPrefix, StringComparison.Ordinal))
            {
                notes.Add(line);
                continue;
            }

            AddEntry();
            version = line.Substring(EntryPrefix.Length).Trim();
            notes.Clear();
        }

        AddEntry();
        return entries;

        void AddEntry()
        {
            if (version is not null)
                entries.Add(new ChangelogEntry(version, string.Join('\n', notes).Trim()));
        }
    }
}
