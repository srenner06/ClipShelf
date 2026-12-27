using ClipShelf.Core.Pins;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Pins;

public sealed class PinnedItemsTests : IDisposable
{
    private readonly TemporaryFolder _library = new();

    public void Dispose() => _library.Dispose();

    [Fact]
    public void Lists_games_before_projects()
    {
        var settings = new ClipShelfSettings { LibraryFolder = _library.Path };
        var cover = _library.AddFile("Sekiro/cover.jpg");
        var thumbnail = _library.AddFile("Inari/Projects/Kanae/Full fight.jpg");
        _library.AddFile("Inari/Projects/Kanae/Full fight.mp4");
        _library.AddFile("Inari/Projects/Abersham/Footage/a.mp4");

        var items = PinnedItems.Find(settings, [GetFolder("Inari/Projects/Kanae"), GetFolder("Sekiro"), GetFolder("Inari/Projects/Abersham"), GetFolder("Inari")]);

        Assert.Equal(["Inari", "Sekiro", "Abersham", "Kanae"], items.Select(i => i.Name));
        Assert.Equal([null, null, "Abersham", "Kanae"], items.Select(i => i.Project));
        Assert.Equal("Inari", items[items.Count - 1].Game);
        Assert.Equal(cover, items[1].Picture?.FullPath);
        Assert.Equal(thumbnail, items[items.Count - 1].Picture?.FullPath);
    }

    [Fact]
    public void Skips_folders_that_are_no_game_or_project()
    {
        using var otherLibrary = new TemporaryFolder();
        otherLibrary.AddFile("Sekiro/Raw/a.mp4");
        _library.AddFile("Inari/Raw/a.mp4");
        _library.AddFile("Inari/Projects/Kanae/Footage/a.mp4");
        var folders = new[]
        {
            _library.Path,
            GetFolder("Missing"),
            GetFolder("Inari/Raw"),
            GetFolder("Inari/Projects/Kanae/Footage"),
            Path.Combine(otherLibrary.Path, "Sekiro"),
        };

        Assert.Empty(PinnedItems.Find(new ClipShelfSettings { LibraryFolder = _library.Path }, folders));
        Assert.Empty(PinnedItems.Find(new ClipShelfSettings(), [GetFolder("Inari")]));
    }

    private string GetFolder(string relativePath) => Path.Combine(_library.Path, relativePath.Replace('/', Path.DirectorySeparatorChar));
}
