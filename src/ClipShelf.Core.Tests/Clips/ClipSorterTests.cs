using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Clips;

public sealed class ClipSorterTests : IDisposable
{
    private const string Clip = "Sekiro/Raw/2026-01-01 10-00-00.mp4";
    private const string Footage = "Sekiro/Projects/Genichiro/Footage/2026-01-01 10-00-00.mp4";

    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _bin = new();
    private readonly FakeRecycleBin _recycleBin;
    private readonly ClipSorter _sorter;
    private readonly ClipShelfSettings _settings;

    public ClipSorterTests()
    {
        _recycleBin = new FakeRecycleBin(_bin.Path);
        _sorter = new ClipSorter(_recycleBin, new TransferQueue(new FileMover()));
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
    }

    public void Dispose()
    {
        _library.Dispose();
        _bin.Dispose();
    }

    private string FullPath(string relativePath) => Path.GetFullPath(relativePath, _library.Path);

    private bool Exists(string relativePath) => Path.Exists(FullPath(relativePath));

    private Recording AddClip(string relativePath = Clip, int size = 3) =>
        new(_library.AddFile(relativePath, size), "Sekiro", new DateTime(2026, 1, 1), size);

    [Fact]
    public void Moves_a_clip_into_a_new_project()
    {
        _sorter.MoveToProject(_settings, [AddClip()], " Genichiro ");

        Assert.False(Exists(Clip));
        Assert.Equal(3, new FileInfo(FullPath(Footage)).Length);
        Assert.Equal(["Genichiro"], ClipSorter.GetProjectNames(_settings, "Sekiro"));
    }

    [Fact]
    public async Task Undo_restores_the_clip_and_removes_the_new_folders()
    {
        _sorter.MoveToProject(_settings, [AddClip()], "Genichiro");
        await _sorter.UndoAsync();

        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Projects"));
        Assert.Empty(_sorter.LastSorted);
    }

    [Fact]
    public async Task Undo_keeps_folders_that_already_existed()
    {
        Directory.CreateDirectory(FullPath("Sekiro/Projects/Genichiro/Footage"));

        _sorter.MoveToProject(_settings, [AddClip()], "Genichiro");
        await _sorter.UndoAsync();

        Assert.True(Exists("Sekiro/Projects/Genichiro/Footage"));
    }

    [Fact]
    public async Task Undo_keeps_new_folders_that_contain_other_files()
    {
        _sorter.MoveToProject(_settings, [AddClip()], "Genichiro");
        _library.AddFile("Sekiro/Projects/Genichiro/Thumbnail.jpg");
        await _sorter.UndoAsync();

        Assert.True(Exists(Clip));
        Assert.True(Exists("Sekiro/Projects/Genichiro/Thumbnail.jpg"));
    }

    [Fact]
    public async Task Undoes_several_steps_in_reverse_order()
    {
        var second = "Sekiro/Raw/second.mp4";
        _sorter.MoveToProject(_settings, [AddClip()], "Genichiro");
        _sorter.MoveToProject(_settings, [AddClip(second)], "Genichiro");

        Assert.Equal("second.mp4", Assert.Single(await _sorter.UndoAsync()).FileName);
        Assert.True(Exists(second));
        Assert.True(Exists(Footage));

        await _sorter.UndoAsync();
        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Projects"));
        Assert.Empty(await _sorter.UndoAsync());
    }

    [Fact]
    public async Task Moves_an_unused_clip_and_restores_it()
    {
        _sorter.MoveToUnused(_settings, [AddClip()]);
        Assert.True(Exists("Sekiro/Unused/2026-01-01 10-00-00.mp4"));

        await _sorter.UndoAsync();
        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Unused"));
    }

    [Fact]
    public async Task Recycles_and_restores_a_clip()
    {
        _sorter.Delete([AddClip()], isPermanent: false);
        Assert.False(Exists(Clip));

        await _sorter.UndoAsync();
        Assert.Equal(3, new FileInfo(FullPath(Clip)).Length);
    }

    [Fact]
    public async Task Recycles_footage_and_restores_it_to_its_project()
    {
        _sorter.Delete([AddClip(Footage)], isPermanent: false);
        Assert.False(Exists(Footage));

        await _sorter.UndoAsync();

        Assert.True(Exists(Footage));
    }

    [Fact]
    public void Deletes_a_clip_permanently_without_undo()
    {
        _sorter.Delete([AddClip()], isPermanent: true);

        Assert.False(Exists(Clip));
        Assert.Empty(Directory.GetFiles(_bin.Path));
        Assert.Empty(_sorter.LastSorted);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public void Deletes_unused_clips_as_chosen(bool isPermanent, int recycledFiles)
    {
        _sorter.MoveToUnused(_settings with { UnusedClips = UnusedClips.Delete, DeletesPermanently = isPermanent }, [AddClip()]);

        Assert.False(Exists(Clip));
        Assert.Equal(recycledFiles, Directory.GetFiles(_bin.Path).Length);
    }

    [Fact]
    public void Tells_that_the_recycle_bin_is_missing_for_several_clips()
    {
        _recycleBin.RefusedExtension = ".mkv";
        var clips = new[] { AddClip(), AddClip("Sekiro/Raw/refused.mkv") };

        var error = Assert.Throws<SortException>(() => _sorter.Delete(clips, isPermanent: false));

        Assert.True(error.HasNoRecycleBin);
        Assert.False(Exists(Clip));
        Assert.True(Exists("Sekiro/Raw/refused.mkv"));
    }

    [Fact]
    public void Says_that_nothing_was_deleted_without_a_recycle_bin()
    {
        _recycleBin.RefusedExtension = ".mp4";
        var clip = AddClip();

        var error = Assert.Throws<SortException>(() => _sorter.Delete([clip], isPermanent: false));

        Assert.StartsWith(clip.FileName, error.Message);
        Assert.Equal(new RecycleBinRefusedException(clip.FullPath).Message, error.Message);
        Assert.True(Exists(Clip));
    }

    [Fact]
    public void Never_overwrites_a_file_when_moving()
    {
        _library.AddFile(Footage, size: 9);

        Assert.Throws<SortException>(() => _sorter.MoveToProject(_settings, [AddClip()], "Genichiro"));

        Assert.Equal(9, new FileInfo(FullPath(Footage)).Length);
        Assert.True(Exists(Clip));
        Assert.Empty(_sorter.LastSorted);
    }

    [Fact]
    public async Task Never_overwrites_a_file_when_undoing()
    {
        _sorter.MoveToProject(_settings, [AddClip()], "Genichiro");
        _library.AddFile(Clip, size: 9);

        await Assert.ThrowsAsync<SortException>(_sorter.UndoAsync);

        Assert.Equal(9, new FileInfo(FullPath(Clip)).Length);
        Assert.True(Exists(Footage));
        Assert.NotEmpty(_sorter.LastSorted);
    }

    [Fact]
    public async Task Skips_an_undo_that_is_no_longer_possible()
    {
        _sorter.MoveToUnused(_settings, [AddClip("Sekiro/Raw/first.mp4")]);
        _sorter.MoveToProject(_settings, [AddClip()], "Genichiro");
        File.Delete(FullPath(Footage));

        await Assert.ThrowsAsync<SortException>(_sorter.UndoAsync);

        Assert.Equal("first.mp4", Assert.Single(await _sorter.UndoAsync()).FileName);
    }

    [Fact]
    public void Leaves_a_clip_alone_while_it_is_being_recorded()
    {
        var clip = AddClip();
        using var recorder = new FileStream(clip.FullPath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);

        Assert.Throws<SortException>(() => _sorter.MoveToProject(_settings, [clip], "Genichiro"));
        Assert.Throws<SortException>(() => _sorter.MoveToUnused(_settings, [clip]));
        Assert.Throws<SortException>(() => _sorter.Delete([clip], isPermanent: false));

        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Projects"));
    }

    [Fact]
    public void Removes_new_folders_when_the_move_fails()
    {
        var clip = AddClip();
        using var reader = new FileStream(clip.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);

        Assert.Throws<SortException>(() => _sorter.MoveToProject(_settings, [clip], "Genichiro"));

        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Projects"));
    }

    [Fact]
    public void Reports_a_missing_clip()
    {
        var clip = AddClip();
        File.Delete(clip.FullPath);

        Assert.Throws<SortException>(() => _sorter.MoveToUnused(_settings, [clip]));
    }

    [Fact]
    public void Keeps_the_clip_when_recycling_fails()
    {
        _recycleBin.Fails = true;

        Assert.Throws<SortException>(() => _sorter.Delete([AddClip()], isPermanent: false));

        Assert.True(Exists(Clip));
        Assert.Empty(_sorter.LastSorted);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("..")]
    [InlineData("../Elsewhere")]
    [InlineData(@"C:\Elsewhere")]
    [InlineData("What?")]
    [InlineData("Boss.")]
    [InlineData("nul")]
    [InlineData("COM1.old")]
    public void Rejects_invalid_project_names(string name)
    {
        Assert.Throws<SortException>(() => _sorter.MoveToProject(_settings, [AddClip()], name));

        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Projects"));
    }

    [Theory]
    [InlineData("Knightmare King Grimm - Ascended")]
    [InlineData("Mad Mew Mew (Pink)")]
    [InlineData("Boss #1 100% äöü & more")]
    [InlineData("Contra")]
    public void Accepts_normal_names(string name) => Assert.Null(ItemName.GetError(name));

    [Fact]
    public void Lists_no_projects_for_a_game_without_any() => Assert.Empty(ClipSorter.GetProjectNames(_settings, "Sekiro"));
}
