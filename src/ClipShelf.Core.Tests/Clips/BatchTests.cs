using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Clips;

public sealed class BatchTests : IDisposable
{
    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _other = new();
    private readonly TransferQueue _transfers;
    private readonly ClipSorter _sorter;
    private readonly ClipShelfSettings _settings;

    public BatchTests()
    {
        _transfers = new TransferQueue(new FileMover((_, targetPath) => targetPath.StartsWith(_library.Path, StringComparison.Ordinal)));
        _sorter = new ClipSorter(new FakeRecycleBin(Path.Combine(_other.Path, "bin")), _transfers);
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
    }

    public void Dispose()
    {
        _library.Dispose();
        _other.Dispose();
    }

    private Recording AddClip(string name, string game = "Sekiro") =>
        new(_library.AddFile($"{game}/Raw/{name}", 3), game, new DateTime(2026, 1, 1), 3);

    private string[] Files() => Directory
        .GetFiles(_library.Path, "*", SearchOption.AllDirectories)
        .Select(f => Path.GetRelativePath(_library.Path, f).Replace('\\', '/'))
        .Order(StringComparer.Ordinal)
        .ToArray();

    [Fact]
    public async Task One_undo_puts_all_clips_back()
    {
        _sorter.MoveToProject(_settings, [AddClip("a.mp4"), AddClip("b.mp4"), AddClip("c.mp4")], "Genichiro");
        Assert.Equal(["a.mp4", "b.mp4", "c.mp4"], _sorter.LastSorted.Select(c => c.FileName));

        Assert.Equal(3, (await _sorter.UndoAsync()).Count);

        Assert.Equal(["Sekiro/Raw/a.mp4", "Sekiro/Raw/b.mp4", "Sekiro/Raw/c.mp4"], Files());
        Assert.False(Directory.Exists(Path.Combine(_library.Path, "Sekiro", "Projects")));
        Assert.Empty(_sorter.LastSorted);
    }

    [Fact]
    public async Task Undo_only_affects_the_last_step()
    {
        _sorter.MoveToProject(_settings, [AddClip("a.mp4"), AddClip("b.mp4")], "Genichiro");
        _sorter.MoveToUnused(_settings, [AddClip("c.mp4"), AddClip("d.mp4", "Cuphead")]);

        await _sorter.UndoAsync();

        Assert.Equal(["Cuphead/Raw/d.mp4", "Sekiro/Projects/Genichiro/Footage/a.mp4", "Sekiro/Projects/Genichiro/Footage/b.mp4", "Sekiro/Raw/c.mp4"], Files());
        Assert.Equal(2, _sorter.LastSorted.Count);
    }

    [Fact]
    public async Task Moves_the_other_clips_when_one_fails()
    {
        var clips = new[] { AddClip("a.mp4"), AddClip("b.mp4"), AddClip("c.mp4") };
        _library.AddFile("Sekiro/Unused/b.mp4", 9);

        var error = Assert.Throws<SortException>(() => _sorter.MoveToUnused(_settings, clips));

        Assert.StartsWith("2 of 3 clips were moved. b.mp4 already exists", error.Message);
        Assert.Equal(["Sekiro/Raw/b.mp4", "Sekiro/Unused/a.mp4", "Sekiro/Unused/b.mp4", "Sekiro/Unused/c.mp4"], Files());

        await _sorter.UndoAsync();
        Assert.Equal(["Sekiro/Raw/a.mp4", "Sekiro/Raw/b.mp4", "Sekiro/Raw/c.mp4", "Sekiro/Unused/b.mp4"], Files());
    }

    [Fact]
    public async Task A_clip_that_cannot_be_undone_does_not_stop_the_others()
    {
        _sorter.MoveToUnused(_settings, [AddClip("a.mp4"), AddClip("b.mp4")]);
        AddClip("b.mp4");

        var error = await Assert.ThrowsAsync<SortException>(_sorter.UndoAsync);

        Assert.StartsWith("1 of 2 clips were put back. b.mp4 can't be restored", error.Message);
        Assert.Equal(["Sekiro/Raw/a.mp4", "Sekiro/Raw/b.mp4", "Sekiro/Unused/b.mp4"], Files());
        Assert.Equal("b.mp4", _sorter.LastSorted.Single().FileName);
    }

    [Fact]
    public async Task Undo_brings_all_clips_back_from_another_drive()
    {
        var settings = _settings with { UnusedClips = UnusedClips.Archive, ArchiveFolder = _other.Path };
        _sorter.MoveToUnused(settings, [AddClip("a.mp4"), AddClip("b.mp4"), AddClip("c.mp4")]);
        await WaitForTransfersAsync();
        Assert.Empty(Files());

        await _sorter.UndoAsync();
        await WaitForTransfersAsync();

        Assert.Equal(["Sekiro/Raw/a.mp4", "Sekiro/Raw/b.mp4", "Sekiro/Raw/c.mp4"], Files());
        Assert.False(Directory.Exists(Path.Combine(_other.Path, "Sekiro")));
    }

    private Task WaitForTransfersAsync() => Task.WhenAll(_transfers.Active.Select(t => t.Completion));
}
