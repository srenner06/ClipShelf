using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Storage;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Clips;

public sealed class SharedFootageTests : IDisposable
{
    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _backup = new();
    private readonly ManualResetEventSlim _gate = new(initialState: true);
    private readonly TransferQueue _transfers;
    private readonly FootageArchive _archive;
    private readonly SharedFootage _shared;
    private readonly ClipShelfSettings _settings;
    private readonly string _original;

    public SharedFootageTests()
    {
        _transfers = new TransferQueue(new FileMover((_, _) =>
        {
            _gate.Wait(TimeSpan.FromSeconds(10));
            return false;
        }));
        _archive = new FootageArchive(_transfers);
        _shared = new SharedFootage(_transfers);
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path, ArchiveFolder = _backup.Path };
        _original = _library.AddFile("Hollow Knight/Projects/Gameplay/Footage/a.mp4", size: 3);
    }

    public void Dispose()
    {
        _gate.Set();
        _transfers.StopAsync().Wait(TimeSpan.FromSeconds(10));
        _library.Dispose();
        _backup.Dispose();
    }

    private string ArchivedPath => Path.Combine(_backup.Path, "Hollow Knight", "a.mp4");

    private Project Load(string name) => ProjectLibrary.GetProject(_settings, "Hollow Knight", name);

    private void Share(string projectName = "Boss") => _shared.Share(_settings, Load("Gameplay").Footage.Single(), projectName);

    private IReadOnlyDictionary<string, IReadOnlyList<string>> FindOthers(string name) => SharedFootage.FindOtherProjects(_settings, Load(name));

    private Task WaitAsync() => Task.WhenAll(_transfers.Active.Select(t => t.Completion)).WaitAsync(TimeSpan.FromSeconds(10));

    private async Task ArchiveAsync(string name)
    {
        _archive.Archive(_settings, Load(name));
        await WaitAsync();
        Assert.Empty(_transfers.Failed);
    }

    private async Task BringBackAsync(string name)
    {
        var project = Load(name);
        _archive.BringBack(_settings, project, FootageArchive.GetClips(project).Single());
        await WaitAsync();
        Assert.Empty(_transfers.Failed);
    }

    [Fact]
    public void Shows_the_same_file_in_both_projects()
    {
        Assert.Empty(FindOthers("Gameplay"));

        Share(" Boss ");

        var copy = Load("Boss").Footage.Single();
        File.WriteAllText(_original, "changed");
        Assert.Equal("changed", File.ReadAllText(copy.FullPath));
        Assert.Equal(["Boss"], FindOthers("Gameplay")[_original]);
        Assert.Equal(["Gameplay"], FindOthers("Boss")[copy.FullPath]);
    }

    [Fact]
    public void Does_not_mistake_an_equal_copy_for_the_same_file()
    {
        _library.AddFile("Hollow Knight/Projects/Boss/Footage/a.mp4", size: 3);
        Share("Highlights");

        Assert.Equal(["Highlights"], FindOthers("Gameplay")[_original]);
        Assert.Empty(FindOthers("Boss"));
    }

    [Fact]
    public void Never_replaces_a_recording_in_the_other_project()
    {
        var existing = _library.AddFile("Hollow Knight/Projects/Boss/Footage/a.mp4", size: 5);

        Assert.Throws<SortException>(() => Share());

        Assert.Equal(5, new FileInfo(existing).Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a/b")]
    public void Rejects_invalid_project_names(string name) => Assert.Throws<SortException>(() => Share(name));

    [Fact]
    public void Removes_the_recording_from_one_project_only()
    {
        Share();

        _shared.Remove(_settings, Load("Gameplay"), Load("Gameplay").Footage.Single());

        Assert.Empty(Load("Gameplay").Footage);
        Assert.Single(Load("Boss").Footage);
        Assert.Throws<SortException>(() => _shared.Remove(_settings, Load("Boss"), Load("Boss").Footage.Single()));
        Assert.Single(Load("Boss").Footage);
    }

    [Fact]
    public async Task Archives_one_copy_for_both_projects()
    {
        Share();

        await ArchiveAsync("Gameplay");
        Assert.Single(Load("Boss").Footage);
        Assert.Throws<SortException>(() => _shared.Share(_settings, Load("Boss").Footage.Single(), "Gameplay"));

        await ArchiveAsync("Boss");

        Assert.Empty(Load("Boss").Footage);
        Assert.Equal([ArchivedPath], Directory.GetFiles(_backup.Path, "*", SearchOption.AllDirectories));
        Assert.Equal([ArchivedPath], Load("Gameplay").ArchivedFootage);
        Assert.Equal([ArchivedPath], Load("Boss").ArchivedFootage);
    }

    [Fact]
    public async Task Archives_both_projects_right_after_each_other()
    {
        Share();
        _gate.Reset();

        _archive.Archive(_settings, Load("Gameplay"));
        _archive.Archive(_settings, Load("Boss"));
        _gate.Set();
        await WaitAsync();

        Assert.Empty(_transfers.Failed);
        Assert.Equal([ArchivedPath], Load("Gameplay").ArchivedFootage);
        Assert.Equal([ArchivedPath], Load("Boss").ArchivedFootage);
    }

    [Fact]
    public async Task Keeps_the_archived_copy_another_project_needs()
    {
        Share();
        await ArchiveAsync("Gameplay");
        await ArchiveAsync("Boss");

        await BringBackAsync("Gameplay");
        Assert.True(File.Exists(_original));
        Assert.True(File.Exists(ArchivedPath));
        Assert.Equal([ArchivedPath], Load("Boss").ArchivedFootage);

        await BringBackAsync("Boss");
        Assert.False(File.Exists(ArchivedPath));
        Assert.Equal(["Boss"], FindOthers("Gameplay")[_original]);
    }

    [Fact]
    public async Task Shares_the_file_again_when_it_comes_back()
    {
        Share();
        await ArchiveAsync("Gameplay");

        await BringBackAsync("Gameplay");

        Assert.False(File.Exists(ArchivedPath));
        Assert.Equal(["Boss"], FindOthers("Gameplay")[_original]);
    }

    [Fact]
    public async Task Never_treats_a_different_archived_recording_as_the_same()
    {
        _backup.AddFile("Hollow Knight/a.mp4", size: 3);
        File.WriteAllText(_original, "abc");

        _archive.Archive(_settings, Load("Gameplay"));
        await WaitAsync();

        Assert.Single(_transfers.Failed);
        Assert.Equal("abc", File.ReadAllText(_original));
        Assert.Empty(Load("Gameplay").Data.ArchivedFootage);
    }

    [Fact]
    public void Counts_a_shared_recording_once()
    {
        _library.AddFile("Hollow Knight/Projects/Boss/Boss.mp4", size: 10);
        Share();

        var game = LibrarySpace.Measure(_settings).Games.Single();

        Assert.Equal(3, game.Footage);
        Assert.Equal(13, game.Total);
        Assert.All(game.Projects, p => Assert.Equal((3, 3), (p.Footage, p.SharedFootage)));
        Assert.Equal(0, game.ArchivableFootage);

        _library.AddFile("Hollow Knight/Projects/Gameplay/Gameplay.mp4", size: 1);
        Assert.Equal(3, LibrarySpace.Measure(_settings).FootageOfFinishedProjects);
    }
}
