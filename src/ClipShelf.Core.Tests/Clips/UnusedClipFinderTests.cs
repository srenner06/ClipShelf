using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Moments;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Clips;

public sealed class UnusedClipFinderTests : IDisposable
{
    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _archive = new();
    private readonly TemporaryFolder _recordings = new();
    private readonly TransferQueue _transfers = new(new FileMover((_, _) => false));
    private readonly ClipSorter _sorter;
    private readonly ClipShelfSettings _settings;

    public UnusedClipFinderTests()
    {
        _sorter = new ClipSorter(new FakeRecycleBin(_archive.Path), _transfers);
        _settings = new ClipShelfSettings
        {
            LibraryFolder = _library.Path,
            ArchiveFolder = _archive.Path,
            UnusedClips = UnusedClips.Archive,
            RecordingFolders = new FolderList(_recordings.Path),
        };
        Directory.CreateDirectory(Path.Combine(_library.Path, "Sekiro", "Projects", "Boss", "Footage"));
    }

    public void Dispose()
    {
        _transfers.StopAsync().Wait(TimeSpan.FromSeconds(10));
        _library.Dispose();
        _archive.Dispose();
        _recordings.Dispose();
    }

    private Task WaitAsync() => Task.WhenAll(_transfers.Active.Select(t => t.Completion)).WaitAsync(TimeSpan.FromSeconds(10));

    private IEnumerable<string> FindArchived() => UnusedClipFinder.FindInArchive(_settings, "Sekiro").Select(c => c.FileName);

    private void WriteProject(string archivedPath) =>
        File.WriteAllText(
            Path.Combine(_library.Path, "Sekiro", "Projects", "Boss", "project.json"),
            $$"""{ "ArchivedFootage": [ {{System.Text.Json.JsonSerializer.Serialize(archivedPath)}} ] }""");

    [Fact]
    public void Finds_clips_in_the_game_folder()
    {
        _library.AddFile("Sekiro/Unused/a.mp4");
        _library.AddFile("Sekiro/Unused/notes.txt");
        _library.AddFile("Cuphead/Unused/b.mp4");

        Assert.Equal("a.mp4", Assert.Single(UnusedClipFinder.FindInGameFolder(_settings, "Sekiro")).FileName);
    }

    [Theory]
    [InlineData("Raw")]
    [InlineData("projects ")]
    [InlineData("")]
    public void Never_takes_another_folder_for_the_unused_one(string folderName)
    {
        _library.AddFile("Sekiro/Raw/a.mp4");
        _library.AddFile("Sekiro/Projects/Boss/Footage/b.mp4");

        Assert.Empty(UnusedClipFinder.FindInGameFolder(_settings with { UnusedFolderName = folderName }, "Sekiro"));
    }

    [Fact]
    public void Leaves_out_archived_footage_of_projects()
    {
        _archive.AddFile("Sekiro/unused.mp4");
        WriteProject(_archive.AddFile("Sekiro/used.mp4"));

        Assert.Equal(["unused.mp4"], FindArchived());
    }

    [Fact]
    public void Recognizes_archived_footage_through_another_path_to_the_archive()
    {
        _archive.AddFile("Sekiro/used.mp4");
        WriteProject(@"\\server\recordings\Sekiro\used.mp4");

        Assert.Empty(FindArchived());
    }

    [Fact]
    public void Shows_nothing_while_a_project_cannot_be_read()
    {
        _archive.AddFile("Sekiro/maybe-used.mp4");
        File.WriteAllText(Path.Combine(_library.Path, "Sekiro", "Projects", "Boss", "project.json"), "{ damaged");

        Assert.Throws<SortException>(() => FindArchived().ToArray());
    }

    [Fact]
    public void Leaves_out_the_archive_if_it_is_hidden()
    {
        _archive.AddFile("Sekiro/unused.mp4");
        var hidden = _settings with { ShowsUnusedInArchive = false };

        Assert.Empty(UnusedClipFinder.FindInArchive(hidden, "Sekiro"));
        Assert.Empty(UnusedClipFinder.FindInArchive(hidden with { ArchiveFolder = Path.Combine(_archive.Path, "gone") }, "Sekiro"));
    }

    [Fact]
    public void Says_when_the_archive_is_not_reachable()
    {
        var missing = _settings with { ArchiveFolder = Path.Combine(_archive.Path, "gone") };

        Assert.Throws<SortException>(() => UnusedClipFinder.FindInArchive(missing, "Sekiro"));
        Assert.Empty(UnusedClipFinder.FindInArchive(missing with { UnusedClips = UnusedClips.GameFolder }, "Sekiro"));
        Assert.Empty(UnusedClipFinder.FindInArchive(_settings with { ArchiveFolder = null, UnusedClips = UnusedClips.GameFolder }, "Sekiro"));
    }

    [Fact]
    public async Task Keeps_moments_on_the_way_to_the_archive_and_back()
    {
        var moment = new Moment(TimeSpan.FromSeconds(5), "Phase 2");
        var clip = MediaFiles.ToRecording(new FileInfo(_recordings.AddFile("Nioh/a.mp4", size: 3)), "Nioh");
        MomentStore.Add(Path.Combine(_recordings.Path, "Nioh"), "a.mp4", moment);

        _sorter.MoveToUnused(_settings, [clip]);
        await WaitAsync();
        var unused = Assert.Single(UnusedClipFinder.FindInArchive(_settings, "Nioh"));
        var gameFolder = Path.Combine(_library.Path, "Nioh");
        Assert.Equal(moment, Assert.Single(MomentStore.Load(gameFolder, "a.mp4")));

        _sorter.MoveToInbox(_settings, [unused]);
        await WaitAsync();
        Assert.True(File.Exists(Path.Combine(gameFolder, "Raw", "a.mp4")));
        Assert.False(File.Exists(unused.FullPath));
        Assert.Equal(moment, Assert.Single(MomentStore.Load(gameFolder, "a.mp4")));
    }

    [Fact]
    public void Brings_several_clips_back_with_one_undo()
    {
        var sorter = new ClipSorter(new FakeRecycleBin(_archive.Path), new TransferQueue(new FileMover()));
        _library.AddFile("Sekiro/Unused/a.mp4");
        _library.AddFile("Sekiro/Unused/b.mp4");

        sorter.MoveToInbox(_settings, UnusedClipFinder.FindInGameFolder(_settings, "Sekiro"));

        Assert.Equal(2, sorter.LastSorted.Count);
        Assert.Equal(2, InboxScanner.Scan(_settings).Count(c => c.Game == "Sekiro"));
    }
}
