using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Clips;

public sealed class UnusedClipsArchiveTests : IDisposable
{
    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _backup = new();
    private readonly ManualResetEventSlim _gate = new(initialState: true);
    private readonly TransferQueue _transfers;
    private readonly ClipSorter _sorter;
    private readonly ClipShelfSettings _settings;

    public UnusedClipsArchiveTests()
    {
        _transfers = new TransferQueue(new FileMover((_, _) =>
        {
            _gate.Wait(TimeSpan.FromSeconds(10));
            return false;
        }));
        _sorter = new ClipSorter(new FakeRecycleBin(_backup.Path), _transfers);
        _settings = new ClipShelfSettings
        {
            LibraryFolder = _library.Path,
            UnusedClips = UnusedClips.Archive,
            ArchiveFolder = _backup.Path,
        };
    }

    public void Dispose()
    {
        _gate.Set();
        _transfers.StopAsync().Wait(TimeSpan.FromSeconds(10));
        _library.Dispose();
        _backup.Dispose();
    }

    private Recording AddClip(string name = "a.mp4") =>
        new(_library.AddFile("Sekiro/Raw/" + name, size: 3), "Sekiro", new DateTime(2026, 1, 1), 3);

    private string BackupPath(string name = "a.mp4") => Path.Combine(_backup.Path, "Sekiro", name);

    private Task WaitAsync() => Task.WhenAll(_transfers.Active.Select(t => t.Completion)).WaitAsync(TimeSpan.FromSeconds(10));

    [Fact]
    public async Task Moves_a_clip_and_copies_it_back()
    {
        var clip = AddClip();

        _sorter.MoveToUnused(_settings, [clip]);
        await WaitAsync();
        Assert.True(File.Exists(BackupPath()));
        Assert.False(File.Exists(clip.FullPath));

        Assert.False(Assert.Single(await _sorter.UndoAsync()).IsBack);
        await WaitAsync();
        Assert.True(File.Exists(clip.FullPath));
        Assert.False(Directory.Exists(Path.Combine(_backup.Path, "Sekiro")));
        Assert.Empty(_sorter.LastSorted);
    }

    [Fact]
    public async Task Undo_cancels_a_waiting_clip_without_touching_the_running_one()
    {
        _gate.Reset();
        var first = AddClip("first.mp4");
        var second = AddClip("second.mp4");
        _sorter.MoveToUnused(_settings, [first]);
        _sorter.MoveToUnused(_settings, [second]);

        var undone = Assert.Single(await _sorter.UndoAsync());
        Assert.Equal(new UndoneClip(second.FullPath, IsBack: true), undone);

        _gate.Set();
        await WaitAsync();
        Assert.True(File.Exists(BackupPath("first.mp4")));
        Assert.True(File.Exists(second.FullPath));
        Assert.Equal("first.mp4", _sorter.LastSorted.Single().FileName);
    }

    [Fact]
    public async Task Remembers_a_failed_move_until_it_is_tried_again_or_dismissed()
    {
        var clip = AddClip();
        File.SetAttributes(clip.FullPath, FileAttributes.ReadOnly);
        _sorter.MoveToUnused(_settings, [clip]);
        await WaitAsync();
        Assert.Equal("a.mp4", Assert.Single(_transfers.Failed).FileName);

        _sorter.MoveToUnused(_settings, [clip]);
        await WaitAsync();
        _transfers.Dismiss(Assert.Single(_transfers.Failed));
        Assert.Empty(_transfers.Failed);

        _sorter.MoveToUnused(_settings, [clip]);
        await WaitAsync();
        File.SetAttributes(clip.FullPath, FileAttributes.Normal);
        _sorter.MoveToUnused(_settings, [clip]);
        await WaitAsync();
        Assert.Empty(_transfers.Failed);
    }

    [Fact]
    public async Task A_clip_being_moved_cannot_be_sorted_again()
    {
        _gate.Reset();
        var clip = AddClip();
        _sorter.MoveToUnused(_settings, [clip]);

        Assert.Throws<SortException>(() => _sorter.MoveToUnused(_settings, [clip]));
        Assert.Throws<SortException>(() => _sorter.MoveToProject(_settings, [clip], "Genichiro"));
        Assert.Throws<SortException>(() => _sorter.Delete([clip], isPermanent: false));

        _gate.Set();
        await WaitAsync();
        Assert.True(File.Exists(BackupPath()));
    }

    [Fact]
    public async Task Keeps_the_clip_when_the_transfer_fails()
    {
        _gate.Reset();
        var clip = AddClip();
        _sorter.MoveToUnused(_settings, [clip]);
        var transfer = _transfers.Active.Single();
        _backup.AddFile("Sekiro/a.mp4", size: 9);

        _gate.Set();
        await transfer.Completion.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(TransferState.Failed, transfer.State);
        Assert.NotNull(transfer.Error);
        Assert.True(File.Exists(clip.FullPath));
        Assert.Equal(9, new FileInfo(BackupPath()).Length);
        Assert.Empty(_sorter.LastSorted);
    }

    [Fact]
    public async Task Can_undo_again_when_putting_back_was_cancelled()
    {
        var clip = AddClip();
        _sorter.MoveToUnused(_settings, [clip]);
        await WaitAsync();

        _gate.Reset();
        await _sorter.UndoAsync();
        var stopping = _transfers.StopAsync();
        _gate.Set();
        await stopping.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.True(File.Exists(BackupPath()));
        Assert.Equal("a.mp4", _sorter.LastSorted.Single().FileName);

        await _sorter.UndoAsync();
        await WaitAsync();
        Assert.True(File.Exists(clip.FullPath));
    }

    [Fact]
    public void Never_overwrites_a_file()
    {
        _backup.AddFile("Sekiro/a.mp4", size: 9);
        var clip = AddClip();

        Assert.Throws<SortException>(() => _sorter.MoveToUnused(_settings, [clip]));

        Assert.True(File.Exists(clip.FullPath));
        Assert.Equal(9, new FileInfo(BackupPath()).Length);
    }

    [Fact]
    public void Keeps_the_clip_when_the_folder_is_not_reachable()
    {
        var clip = AddClip();
        var missing = Path.Combine(_backup.Path, "offline");

        Assert.Throws<SortException>(() => _sorter.MoveToUnused(_settings with { ArchiveFolder = missing }, [clip]));

        Assert.True(File.Exists(clip.FullPath));
        Assert.False(Directory.Exists(missing));
        Assert.Empty(_sorter.LastSorted);
    }

    [Fact]
    public async Task Undo_waits_for_the_folder_to_be_reachable_again()
    {
        var clip = AddClip();
        _sorter.MoveToUnused(_settings, [clip]);
        await WaitAsync();

        var offline = _backup.Path + "-offline";
        Directory.Move(_backup.Path, offline);
        await Assert.ThrowsAsync<SortException>(_sorter.UndoAsync);
        Directory.Move(offline, _backup.Path);

        await _sorter.UndoAsync();
        await WaitAsync();
        Assert.True(File.Exists(clip.FullPath));
    }

    [Fact]
    public void Recycles_unused_clips_when_chosen()
    {
        var clip = AddClip();

        _sorter.MoveToUnused(_settings with { UnusedClips = UnusedClips.Delete }, [clip]);

        Assert.False(File.Exists(clip.FullPath));
        Assert.True(_sorter.LastSorted.Single().IsRecycled);
    }
}
