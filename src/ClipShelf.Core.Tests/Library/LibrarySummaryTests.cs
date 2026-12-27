using ClipShelf.Core.Library;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Library;

public sealed class LibrarySummaryTests : IDisposable
{
    private readonly TemporaryFolder _library = new();

    public void Dispose() => _library.Dispose();

    [Fact]
    public void Counts_games_and_new_clips()
    {
        _library.AddFile("Sekiro/Raw/a.mp4");
        _library.AddFile("Sekiro/Raw/b.mkv");
        _library.AddFile("Cuphead/New/c.mp4");

        Assert.Equal(new LibrarySummary(2, 1, 2), LibrarySummary.Load(_library.Path, "Raw", "Projects"));
        Assert.Equal(new LibrarySummary(2, 1, 1), LibrarySummary.Load(_library.Path, "New", "Projects"));
        Assert.Equal(new LibrarySummary(2, 0, 0), LibrarySummary.Load(_library.Path, "Clips", "Projects"));

        _library.AddFile("d.mp4");
        Assert.Equal(new LibrarySummary(2, 1, 3), LibrarySummary.Load(_library.Path, "Raw", "Projects"));
    }
}
