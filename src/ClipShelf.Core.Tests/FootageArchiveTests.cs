using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests;

public sealed class FootageArchiveTests : IDisposable
{
    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _backup = new();
    private readonly ManualResetEventSlim _gate = new(initialState: true);
    private readonly TransferQueue _transfers;
    private readonly FootageArchive _archive;
    private readonly ClipShelfSettings _settings;

    public FootageArchiveTests()
    {
        _transfers = new TransferQueue(new FileMover((_, _) =>
        {
            _gate.Wait(TimeSpan.FromSeconds(10));
            return false;
        }));
        _archive = new FootageArchive(_transfers);
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path, ArchiveFolder = _backup.Path };
    }

    public void Dispose()
    {
        _gate.Set();
        _transfers.StopAsync().Wait(TimeSpan.FromSeconds(10));
        _library.Dispose();
        _backup.Dispose();
    }

    private string AddClip(string name) => _library.AddFile("Sekiro/Projects/Genichiro/Footage/" + name, size: 3);

    private string BackupPath(string name) => Path.Combine(_backup.Path, "Sekiro", name);

    private Project Load() => ProjectLibrary.GetProject(_settings, "Sekiro", "Genichiro");

    private Task WaitAsync() => WaitAsync(Task.WhenAll(_transfers.Active.Select(t => t.Completion)));

    private static Task WaitAsync(Task task) => task.WaitAsync(TimeSpan.FromSeconds(10));

    [Fact]
    public async Task Archives_all_clips_and_brings_one_back()
    {
        var first = AddClip("a.mp4");
        AddClip("b.mp4");

        _archive.Archive(_settings, Load());
        await WaitAsync();

        var archived = Load();
        Assert.Empty(archived.Footage);
        var clips = FootageArchive.GetClips(archived);
        Assert.Equal([BackupPath("a.mp4"), BackupPath("b.mp4")], clips.Select(c => c.FullPath).Order());
        Assert.All(clips, c => Assert.Equal(3, c.SizeInBytes));

        _archive.BringBack(_settings, archived, clips.Single(c => c.FileName == "a.mp4"));
        await WaitAsync();

        Assert.True(File.Exists(first));
        Assert.False(File.Exists(BackupPath("a.mp4")));
        Assert.Equal([BackupPath("b.mp4")], Load().Data.ArchivedFootage);
    }

    [Fact]
    public async Task Knows_the_new_place_before_the_move_is_done()
    {
        _gate.Reset();
        AddClip("a.mp4");
        _archive.Archive(_settings, Load());

        var moving = Load();
        Assert.True(_archive.IsBusy(moving));
        Assert.Equal([BackupPath("a.mp4")], moving.Data.ArchivedFootage);
        Assert.Single(moving.Footage);
        Assert.Empty(moving.ArchivedFootage);

        _gate.Set();
        await WaitAsync();
        Assert.False(_archive.IsBusy(moving));
        Assert.Single(Load().ArchivedFootage);
    }

    [Fact]
    public async Task Forgets_the_place_when_the_move_is_cancelled()
    {
        _gate.Reset();
        var first = AddClip("a.mp4");
        var second = AddClip("b.mp4");
        _archive.Archive(_settings, Load());

        var stopping = _transfers.StopAsync();
        _gate.Set();
        await WaitAsync(stopping);

        Assert.True(File.Exists(first));
        Assert.True(File.Exists(second));
        Assert.Empty(Load().Data.ArchivedFootage);
    }

    [Fact]
    public void Moves_nothing_when_one_name_is_taken()
    {
        AddClip("a.mp4");
        AddClip("b.mp4");
        _backup.AddFile("Sekiro/b.mp4", size: 1);

        Assert.Throws<SortException>(() => _archive.Archive(_settings, Load()));

        Assert.Equal(2, Load().Footage.Count);
        Assert.Empty(Load().Data.ArchivedFootage);
        Assert.Empty(_transfers.Active);
    }

    [Fact]
    public void Moves_nothing_when_two_clips_share_a_name()
    {
        AddClip("a.mp4");
        AddClip("Extra/a.mp4");

        Assert.Throws<SortException>(() => _archive.Archive(_settings, Load()));
        Assert.Empty(_transfers.Active);
    }

    [Fact]
    public void Moves_nothing_when_the_details_cannot_be_saved()
    {
        AddClip("a.mp4");
        File.WriteAllText(Path.Combine(Load().Folder, ProjectStore.FileName), "{");

        Assert.Throws<SortException>(() => _archive.Archive(_settings, Load()));
        Assert.Empty(_transfers.Active);
    }

    [Fact]
    public void Needs_a_reachable_folder_outside_the_library()
    {
        AddClip("a.mp4");
        var project = Load();

        Assert.Throws<SortException>(() => _archive.Archive(_settings with { ArchiveFolder = null }, project));
        Assert.Throws<SortException>(() => _archive.Archive(_settings with { ArchiveFolder = _library.Path }, project));
        Assert.Throws<SortException>(() => _archive.Archive(_settings with { ArchiveFolder = Path.Combine(_backup.Path, "missing") }, project));
        Assert.Empty(Load().Data.ArchivedFootage);
    }

    [Fact]
    public void Uses_the_unused_clips_folder_unless_another_one_is_chosen()
    {
        var settings = new ClipShelfSettings { OtherUnusedFolder = @"M:\Backup" };

        Assert.Null(FootageArchive.GetFolder(settings));
        Assert.Equal(@"M:\Backup", FootageArchive.GetFolder(settings with { UnusedClips = UnusedClips.OtherFolder }));
        Assert.Equal(@"N:\Archive", FootageArchive.GetFolder(settings with { UnusedClips = UnusedClips.OtherFolder, ArchiveFolder = @"N:\Archive" }));
    }

    [Fact]
    public void Links_and_unlinks_a_recording_without_moving_it()
    {
        AddClip("a.mp4");
        var path = _backup.AddFile("Sekiro/old.mp4", size: 5);

        FootageArchive.Link(_settings, Load(), [path]);
        var clip = Assert.Single(FootageArchive.GetClips(Load()));
        Assert.Equal(new ArchivedClip(path, 5), clip);
        Assert.Throws<SortException>(() => FootageArchive.Link(_settings, Load(), [path]));

        FootageArchive.Unlink(Load(), clip);
        Assert.Empty(Load().ArchivedFootage);
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void Links_only_videos_outside_the_library()
    {
        AddClip("a.mp4");
        var inLibrary = _library.AddFile("Sekiro/Raw/b.mp4");
        var sameName = _backup.AddFile("a.mp4");
        var text = _backup.AddFile("notes.txt");

        foreach (var path in new[] { inLibrary, sameName, text })
            Assert.Throws<SortException>(() => FootageArchive.Link(_settings, Load(), [path]));

        Assert.Empty(Load().Data.ArchivedFootage);
    }

    [Fact]
    public void Shows_a_clip_that_cannot_be_reached()
    {
        AddClip("a.mp4");
        var path = _backup.AddFile("old.mp4");
        FootageArchive.Link(_settings, Load(), [path]);
        File.Delete(path);

        var clip = Assert.Single(FootageArchive.GetClips(Load()));
        Assert.False(clip.IsAvailable);
        Assert.Throws<SortException>(() => _archive.BringBack(_settings, Load(), clip));
        Assert.Single(Load().ArchivedFootage);
    }

    [Fact]
    public void Cleans_up_interrupted_copies()
    {
        var bringingBack = AddClip("a.mp4" + FileMover.PartialExtension);
        var archiving = _backup.AddFile("Sekiro/b.mp4" + FileMover.PartialExtension);
        var clip = AddClip("c.mp4");

        FileMover.DeleteLeftovers(_settings);

        Assert.False(File.Exists(bringingBack));
        Assert.False(File.Exists(archiving));
        Assert.True(File.Exists(clip));
    }
}
