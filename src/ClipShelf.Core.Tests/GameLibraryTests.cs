using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests;

public sealed class GameLibraryTests : IDisposable
{
    private readonly TemporaryFolder _library = new();
    private readonly ClipShelfSettings _settings;

    public GameLibraryTests()
    {
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
    }

    public void Dispose() => _library.Dispose();

    [Fact]
    public void Lists_games_with_their_clips_and_projects()
    {
        _library.AddFile("Sekiro/Raw/a.mp4");
        _library.AddFile("Sekiro/Raw/b.mp4");
        _library.AddFile("Sekiro/Projects/Genichiro/Footage/c.mp4");
        _library.AddFile("Inari/Raw/d.mp4");

        Assert.Equal([new Game("Inari", 1, 0, IsSetUp: false), new Game("Sekiro", 2, 1, IsSetUp: true)], GameLibrary.Scan(_settings));
    }

    [Fact]
    public void Creates_a_new_game()
    {
        GameLibrary.Create(_settings, " Hades ");

        Assert.Equal([new Game("Hades", 0, 0, IsSetUp: true)], GameLibrary.Scan(_settings));
    }

    [Fact]
    public void Sets_up_a_game_that_only_has_recordings()
    {
        var clip = _library.AddFile("Inari/Raw/d.mp4", size: 5);

        GameLibrary.SetUp(_settings, "Inari");

        Assert.Equal([new Game("Inari", 1, 0, IsSetUp: true)], GameLibrary.Scan(_settings));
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
