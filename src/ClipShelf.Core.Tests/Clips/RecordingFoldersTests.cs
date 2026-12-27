using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Moments;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Clips;

public sealed class RecordingFoldersTests : IDisposable
{
    private static readonly Moment Moment = new(TimeSpan.FromSeconds(30), "good part");

    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _obs = new();
    private readonly TemporaryFolder _amd = new();
    private readonly TransferQueue _transfers;
    private readonly ClipSorter _sorter;
    private readonly ClipShelfSettings _settings;
    private bool _isSameDrive = true;

    public RecordingFoldersTests()
    {
        _transfers = new TransferQueue(new FileMover((_, _) => _isSameDrive));
        _sorter = new ClipSorter(new FakeRecycleBin(Path.Combine(_library.Path, "bin")), _transfers);
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path, RecordingFolders = new FolderList(_obs.Path, _amd.Path) };
    }

    public void Dispose()
    {
        _transfers.StopAsync().Wait(TimeSpan.FromSeconds(10));
        _library.Dispose();
        _obs.Dispose();
        _amd.Dispose();
    }

    private IReadOnlyList<Recording> Clips => InboxScanner.Scan(_settings);

    private string GetPath(string path) => Path.Combine(_library.Path, path);

    private Task WaitAsync() => Task.WhenAll(_transfers.Active.Select(t => t.Completion)).WaitAsync(TimeSpan.FromSeconds(10));

    [Fact]
    public void Lists_clips_of_all_folders_with_the_newest_first()
    {
        _library.AddFile("Sekiro/Raw/2026-01-01 10-00-00.mp4");
        _obs.AddFile("2026-01-03 10-00-00.mp4");
        _amd.AddFile("Sekiro/2026-01-02 10-00-00.mp4");
        _amd.AddFile("Cuphead/Raw/2026-01-04 10-00-00.mp4");

        Assert.Equal(["Cuphead", "", "Sekiro", "Sekiro"], Clips.Select(c => c.Game));
    }

    [Theory]
    [InlineData("HollowKnight", "Hollow Knight")]
    [InlineData("hollow knight", "Hollow Knight")]
    [InlineData("Celeste", "Celeste")]
    [InlineData("Desktop", "")]
    [InlineData("Replays", "")]
    [InlineData("unknown", "")]
    public void Recognizes_the_game_by_its_folder(string folder, string game)
    {
        Directory.CreateDirectory(GetPath("Hollow Knight"));
        _amd.AddFile(folder + "/a.mp4");

        Assert.Equal(game, Assert.Single(Clips).Game);
    }

    [Fact]
    public void Treats_a_recorder_folder_in_the_main_folder_as_a_game_only_with_projects()
    {
        _library.AddFile("unknown/a.mp4");
        _library.AddFile("Desktop/b.mp4");
        _library.AddFile("Desktop/Projects/Test/Footage/c.mp4");

        Assert.Equal([("a.mp4", ""), ("b.mp4", "Desktop")], Clips.Select(c => (c.FileName, c.Game)).Order());
        Assert.Equal("Desktop", Assert.Single(GameLibrary.Scan(_settings)).Name);
        Assert.Equal(new LibrarySummary(1, 0, 2), LibrarySummary.Load(_library.Path, "Raw", "Projects"));
    }

    [Fact]
    public void Leaves_out_the_main_folder_the_archive_and_other_recording_folders_inside()
    {
        using var videos = new TemporaryFolder();
        videos.AddFile("a.mp4");
        videos.AddFile("ClipShelf/b.mp4");
        videos.AddFile("Archive/c.mp4");
        videos.AddFile("Radeon/d.mp4");
        var settings = new ClipShelfSettings
        {
            LibraryFolder = Path.Combine(videos.Path, "ClipShelf"),
            ArchiveFolder = Path.Combine(videos.Path, "Archive"),
            RecordingFolders = new FolderList(videos.Path, Path.Combine(videos.Path, "Radeon")),
        };

        Assert.Equal(["a.mp4", "b.mp4", "d.mp4"], InboxScanner.Scan(settings).Select(c => c.FileName).Order());
        Assert.All(InboxScanner.Scan(settings), c => Assert.False(c.HasGame));
    }

    [Fact]
    public void Ignores_a_missing_folder()
    {
        _obs.AddFile("a.mp4");

        Assert.Single(InboxScanner.Scan(_settings with { RecordingFolders = _settings.RecordingFolders.Add(Path.Combine(_obs.Path, "gone")) }));
    }

    [Fact]
    public async Task Moves_a_clip_with_its_moments_to_the_main_folder_and_back()
    {
        var path = _amd.AddFile("Sekiro/a.mp4", 3);
        var momentsFolder = ClipOrigin.GetMomentsFolder(_settings, path);
        MomentStore.Add(momentsFolder, "a.mp4", Moment);

        _sorter.MoveToProject(_settings, Clips, "Genichiro");

        Assert.Equal(Path.Combine(_amd.Path, "Sekiro"), momentsFolder);
        Assert.True(File.Exists(GetPath("Sekiro/Projects/Genichiro/Footage/a.mp4")));
        Assert.Equal([Moment], MomentStore.Load(GetPath("Sekiro"), "a.mp4"));
        Assert.Empty(MomentStore.Load(momentsFolder, "a.mp4"));

        await _sorter.UndoAsync();

        Assert.True(File.Exists(path));
        Assert.Equal([Moment], MomentStore.Load(momentsFolder, "a.mp4"));
        Assert.False(Directory.Exists(GetPath("Sekiro")));
    }

    [Fact]
    public async Task Copies_a_clip_from_another_drive_with_its_moments_and_back()
    {
        _isSameDrive = false;
        var path = _obs.AddFile("a.mp4", 3);
        MomentStore.Add(_obs.Path, "a.mp4", Moment);

        _sorter.MoveToProject(_settings, GameLibrary.AssignGame(_settings, Clips, "Sekiro"), "Genichiro");
        await WaitAsync();

        Assert.True(File.Exists(GetPath("Sekiro/Projects/Genichiro/Footage/a.mp4")));
        Assert.False(File.Exists(path));
        Assert.Equal([Moment], MomentStore.Load(GetPath("Sekiro"), "a.mp4"));

        Assert.False(Assert.Single(await _sorter.UndoAsync()).IsBack);
        await WaitAsync();

        Assert.True(File.Exists(path));
        Assert.Equal([Moment], MomentStore.Load(_obs.Path, "a.mp4"));
        Assert.False(Directory.Exists(GetPath("Sekiro")));
    }

    [Fact]
    public async Task Leaves_nothing_behind_when_copying_fails()
    {
        _isSameDrive = false;
        var path = _obs.AddFile("Sekiro/a.mp4", 3);
        File.SetAttributes(path, FileAttributes.ReadOnly);

        _sorter.MoveToProject(_settings, Clips, "Genichiro");
        await WaitAsync();
        File.SetAttributes(path, FileAttributes.Normal);

        Assert.Single(_transfers.Failed);
        Assert.Empty(_sorter.LastSorted);
        Assert.True(File.Exists(path));
        Assert.False(Directory.Exists(GetPath("Sekiro")));
    }

    [Fact]
    public async Task Moves_a_clip_to_another_game()
    {
        var path = _library.AddFile("Cuphead/Raw/a.mp4", 3);
        MomentStore.Add(GetPath("Cuphead"), "a.mp4", Moment);

        _sorter.MoveToProject(_settings, GameLibrary.AssignGame(_settings, Clips, "Sekiro"), "Genichiro");
        Assert.Equal([Moment], MomentStore.Load(GetPath("Sekiro"), "a.mp4"));

        await _sorter.UndoAsync();
        Assert.True(File.Exists(path));
        Assert.Equal([Moment], MomentStore.Load(GetPath("Cuphead"), "a.mp4"));
    }

    [Fact]
    public void Counts_clips_for_known_and_new_games()
    {
        _library.AddFile("Sekiro/Raw/a.mp4");
        _amd.AddFile("Sekiro/b.mp4");
        _amd.AddFile("Cuphead/c.mp4");
        _obs.AddFile("d.mp4");

        var clips = LibraryOverview.Load(_settings).ClipsToSort;

        Assert.Equal("", clips[0].Game);
        Assert.Equal([("Cuphead", 1), ("Sekiro", 2)], clips.Skip(1).Select(c => (c.Game, c.Count)).Order());
        Assert.Equal(2, GameLibrary.GetGame(_settings, "Sekiro").UnsortedClips);
        Assert.Equal("Sekiro", Assert.Single(GameLibrary.Scan(_settings)).Name);
    }

    [Fact]
    public void Summarizes_a_folder()
    {
        _obs.AddFile("a.mp4");
        _obs.AddFile("Sekiro/Projects/Genichiro/Footage/b.mp4");

        Assert.Equal(new RecordingFolderSummary(true, true, 1, 1), RecordingFolderSummary.Load(_settings, _obs.Path));
        Assert.False(RecordingFolderSummary.Load(_settings, Path.Combine(_obs.Path, "gone")).IsReachable);
    }

    [Fact]
    public void Removes_unfinished_copies()
    {
        var leftover = _obs.AddFile("Sekiro/a.mp4" + FileMover.PartialExtension);

        FileMover.DeleteLeftovers(_settings);

        Assert.False(File.Exists(leftover));
    }
}
