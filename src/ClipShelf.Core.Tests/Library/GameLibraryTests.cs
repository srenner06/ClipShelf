using ClipShelf.Core.Clips;
using ClipShelf.Core.Library;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Library;

public sealed class GameLibraryTests : IDisposable
{
    private readonly TemporaryFolder _library = new();
    private readonly ClipShelfSettings _settings;

    public GameLibraryTests()
    {
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
    }

    private IEnumerable<(string Name, int UnsortedClips, int Projects, bool IsSetUp)> Summaries =>
        GameLibrary.Scan(_settings).Select(g => (g.Name, g.UnsortedClips, g.Projects, g.IsSetUp));

    public void Dispose() => _library.Dispose();

    [Fact]
    public void Lists_games_with_their_clips_and_projects()
    {
        _library.AddFile("Sekiro/Raw/a.mp4");
        _library.AddFile("Sekiro/Raw/b.mp4");
        _library.AddFile("Sekiro/Projects/Genichiro/Footage/c.mp4");
        _library.AddFile("Inari/Raw/d.mp4");

        Assert.Equal([("Inari", 1, 0, false), ("Sekiro", 2, 1, true)], Summaries);
    }

    [Theory]
    [InlineData("Sekiro/Raw")]
    [InlineData("Sekiro/Projects/Owl/Footage")]
    [InlineData("Sekiro")]
    public void Any_change_to_a_game_counts_as_used(string changedFolder)
    {
        _library.AddFile("Sekiro/Raw/a.mp4");
        _library.AddFile("Sekiro/Projects/Owl/Footage/b.mp4");
        var longAgo = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        foreach (var folder in Directory.GetDirectories(_library.Path, "*", SearchOption.AllDirectories))
            Directory.SetLastWriteTimeUtc(folder, longAgo);

        Assert.Equal(longAgo, GameLibrary.GetGame(_settings, "Sekiro").LastUsed);

        Directory.SetLastWriteTimeUtc(Path.Combine(_library.Path, changedFolder), longAgo.AddDays(5));

        Assert.Equal(longAgo.AddDays(5), GameLibrary.GetGame(_settings, "Sekiro").LastUsed);
    }

    [Fact]
    public void Creates_a_new_game()
    {
        GameLibrary.Create(_settings, " Hades ");

        Assert.Equal([("Hades", 0, 0, true)], Summaries);
    }

    [Fact]
    public void Sets_up_a_game_that_only_has_recordings()
    {
        var clip = _library.AddFile("Inari/Raw/d.mp4", size: 5);

        GameLibrary.SetUp(_settings, "Inari");

        Assert.Equal([("Inari", 1, 0, true)], Summaries);
        Assert.Equal(5, new FileInfo(clip).Length);
    }

    [Fact]
    public void Refuses_a_game_that_already_exists()
    {
        _library.AddFile("Inari/Raw/d.mp4");

        Assert.Throws<SortException>(() => GameLibrary.Create(_settings, "inari"));

        Assert.False(GameLibrary.Scan(_settings).Single().IsSetUp);
    }

    [Theory]
    [InlineData("")]
    [InlineData("../Elsewhere")]
    [InlineData("nul")]
    public void Rejects_invalid_game_names(string name)
    {
        Assert.Throws<SortException>(() => GameLibrary.Create(_settings, name));

        Assert.Empty(GameLibrary.Scan(_settings));
    }

    [Fact]
    public void Does_not_recreate_a_game_that_is_gone() =>
        Assert.Throws<SortException>(() => GameLibrary.SetUp(_settings, "Gone"));
}
