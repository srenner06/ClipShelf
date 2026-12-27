using ClipShelf.Core.Updates;

namespace ClipShelf.Core.Tests.Updates;

public sealed class ChangelogTests
{
    [Fact]
    public void Reads_the_notes_of_each_version()
    {
        var entries = Changelog.Parse("# Changelog\r\n\r\n## 1.1.0\r\n\r\n### New\r\n- Pins\r\n\r\n## 1.0.0\r\nFirst version.\r\n");

        Assert.Equal([new ChangelogEntry("1.1.0", "### New\n- Pins"), new ChangelogEntry("1.0.0", "First version.")], entries);
    }

    [Fact]
    public void Has_no_entries_without_versions() => Assert.Empty(Changelog.Parse("# Changelog\n\nNothing yet."));
}
