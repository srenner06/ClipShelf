using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Moments;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Clips;

public sealed class RecordingRenamerTests : IDisposable
{
    private static readonly Moment Phase = new(TimeSpan.FromMinutes(5), "phase two");

    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _recycleBin = new();
    private readonly ClipShelfSettings _settings;
    private readonly TransferQueue _transfers = new(new FileMover());
    private readonly ClipSorter _sorter;
    private readonly RecordingRenamer _renamer;

    public RecordingRenamerTests()
    {
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
        _sorter = new ClipSorter(new FakeRecycleBin(_recycleBin.Path), _transfers);
        _renamer = new RecordingRenamer(_transfers, _sorter);
    }

    public void Dispose()
    {
        _library.Dispose();
        _recycleBin.Dispose();
    }

    private string GameFolder => Path.Combine(_library.Path, "Sekiro");

    private Recording AddInboxClip(string name)
    {
        var path = _library.AddFile($"Sekiro/Raw/{name}", size: 3);
        return InboxScanner.Scan(_settings).Single(c => c.FullPath == path);
    }

    private Recording LoadClip(string project) => ProjectLibrary.GetProject(_settings, "Sekiro", project).Footage.Single();

    [Fact]
    public void Keeps_the_extension_and_the_moments()
    {
        var clip = AddInboxClip("old.mp4");
        MomentStore.Add(GameFolder, "old.mp4", Phase);

        var newPath = _renamer.Rename(_settings, clip, " Genichiro ");

        Assert.Equal(Path.Combine(GameFolder, "Raw", "Genichiro.mp4"), newPath);
        Assert.True(File.Exists(newPath));
        Assert.False(File.Exists(clip.FullPath));
        Assert.Equal([Phase], MomentStore.Load(GameFolder, "Genichiro.mp4"));
        Assert.Empty(MomentStore.Load(GameFolder, "old.mp4"));
    }

    [Fact]
    public void Can_change_only_the_case()
    {
        var clip = AddInboxClip("boss.mp4");
        MomentStore.Add(GameFolder, "boss.mp4", Phase);

        _renamer.Rename(_settings, clip, "Boss");

        Assert.Equal("Boss.mp4", InboxScanner.Scan(_settings).Single().FileName);
        Assert.Equal([Phase], MomentStore.Load(GameFolder, "Boss.mp4"));
    }

    [Theory]
    [InlineData("Sekiro/Raw/taken.mp4")]
    [InlineData("Sekiro/Projects/Owl/Footage/taken.mp4")]
    public void Refuses_a_name_another_recording_of_the_game_has(string otherFile)
    {
        var clip = AddInboxClip("old.mp4");
        _library.AddFile(otherFile, size: 3);

        Assert.Throws<SortException>(() => _renamer.Rename(_settings, clip, "Taken"));

        Assert.True(File.Exists(clip.FullPath));
    }

    [Fact]
    public void Leaves_the_same_recording_in_another_project_alone()
    {
        _library.AddFile("Sekiro/Projects/Gameplay/Footage/old.mp4", size: 3);
        new SharedFootage(_transfers).Share(_settings, LoadClip("Gameplay"), "Boss");
        MomentStore.Add(GameFolder, "old.mp4", Phase);

        _renamer.Rename(_settings, LoadClip("Boss"), "new");

        Assert.Equal("old.mp4", LoadClip("Gameplay").FileName);
        Assert.Equal("new.mp4", LoadClip("Boss").FileName);
        Assert.Equal([Phase], MomentStore.Load(GameFolder, "old.mp4"));
        Assert.Equal([Phase], MomentStore.Load(GameFolder, "new.mp4"));
        Assert.Equal(["Gameplay"], SharedFootage.FindOtherProjects(_settings, ProjectLibrary.GetProject(_settings, "Sekiro", "Boss")).Values.Single());
    }

    [Fact]
    public async Task Sorting_can_still_be_undone()
    {
        var clip = AddInboxClip("old.mp4");
        MomentStore.Add(GameFolder, "old.mp4", Phase);
        _sorter.MoveToProject(_settings, [clip], "Genichiro");
        _renamer.Rename(_settings, LoadClip("Genichiro"), "new");

        await _sorter.UndoAsync();

        Assert.Equal("new.mp4", InboxScanner.Scan(_settings).Single().FileName);
        Assert.Equal([Phase], MomentStore.Load(GameFolder, "new.mp4"));
    }

    [Fact]
    public void Keeps_the_file_name_when_the_moments_cannot_be_read()
    {
        var clip = AddInboxClip("old.mp4");
        File.WriteAllText(Path.Combine(GameFolder, MomentStore.FileName), "{ damaged");

        Assert.Throws<SortException>(() => _renamer.Rename(_settings, clip, "new"));

        Assert.True(File.Exists(clip.FullPath));
    }

    [Fact]
    public void Refuses_a_recording_that_is_still_being_written()
    {
        var clip = AddInboxClip("old.mp4");
        using var stream = new FileStream(clip.FullPath, FileMode.Open, FileAccess.Write, FileShare.Read);

        Assert.Throws<SortException>(() => _renamer.Rename(_settings, clip, "new"));
    }
}
