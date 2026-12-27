using ClipShelf.Core.Settings;
using ClipShelf.Core.Storage;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Storage;

public sealed class LibrarySpaceTests : IDisposable
{
    private readonly TemporaryFolder _library = new();
    private readonly ClipShelfSettings _settings;

    public LibrarySpaceTests()
    {
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
    }

    public void Dispose() => _library.Dispose();

    [Fact]
    public void Splits_a_game_into_its_parts()
    {
        _library.AddFile("Sekiro/cover.jpg", size: 1);
        _library.AddFile("Sekiro/Raw/a.mp4", size: 10);
        _library.AddFile("Sekiro/Unused/b.mp4", size: 20);
        _library.AddFile("Sekiro/Projects/Genichiro/Footage/c.mp4", size: 300);
        _library.AddFile("Sekiro/Projects/Genichiro/Full fight.mov", size: 40);
        _library.AddFile("Sekiro/Projects/Genichiro/Full fight.jpg", size: 2);

        var game = Assert.Single(LibrarySpace.Measure(_settings).Games);
        var project = Assert.Single(game.Projects);

        Assert.Equal((10, 300, 40, 20, 3, 373), (game.NewRecordings, game.Footage, game.Videos, game.UnusedClips, game.OtherFiles, game.Total));
        Assert.Equal((300, 40, 342), (project.Footage, project.Videos, project.Total));
    }

    [Fact]
    public void Lists_the_largest_first_and_leaves_out_empty_games()
    {
        _library.AddFile("Cuphead/Raw/a.mp4", size: 5);
        _library.AddFile("Sekiro/Projects/Ape/Footage/b.mp4", size: 1);
        _library.AddFile("Sekiro/Projects/Owl/Footage/c.mp4", size: 9);
        Directory.CreateDirectory(Path.Combine(_library.Path, "Inari", "Raw"));

        var space = LibrarySpace.Measure(_settings);

        Assert.Equal(["Sekiro", "Cuphead"], space.Games.Select(g => g.Name));
        Assert.Equal(["Owl", "Ape"], space.Games[0].Projects.Select(p => p.Project.Name));
        Assert.Equal(15, space.Total);
    }

    [Fact]
    public void Counts_clips_outside_the_inbox_as_new()
    {
        _library.AddFile("a.mp4", size: 9);
        _library.AddFile("Sekiro/b.mp4", size: 4);
        _library.AddFile("Sekiro/Raw/c.mp4", size: 1);

        var space = LibrarySpace.Measure(_settings);

        Assert.Equal([("", 9, 9), ("Sekiro", 5, 5)], space.Games.Select(g => (g.Name, g.NewRecordings, g.Total)));
    }

    [Fact]
    public void Counts_only_finished_projects_as_archivable()
    {
        _library.AddFile("Sekiro/Projects/Ape/Footage/a.mp4", size: 7);
        _library.AddFile("Sekiro/Projects/Owl/Footage/b.mp4", size: 9);
        _library.AddFile("Sekiro/Projects/Owl/Owl.mp4", size: 3);

        Assert.Equal(9, LibrarySpace.Measure(_settings).FootageOfFinishedProjects);
    }

    [Fact]
    public void Finds_the_free_space_of_the_drive()
    {
        var space = LibrarySpace.Measure(_settings);

        Assert.Equal(Path.GetPathRoot(_library.Path)!.TrimEnd('\\'), space.Drive);
        Assert.True(space.FreeSpace > 0);
    }
}
