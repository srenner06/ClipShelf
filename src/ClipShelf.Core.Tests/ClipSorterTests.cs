namespace ClipShelf.Core.Tests;

public sealed class ClipSorterTests : IDisposable
{
    private const string Clip = "Sekiro/Raw/2026-01-01 10-00-00.mp4";
    private const string Footage = "Sekiro/Videos/Genichiro/Footage/2026-01-01 10-00-00.mp4";

    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _bin = new();
    private readonly FakeRecycleBin _recycleBin;
    private readonly ClipSorter _sorter;
    private readonly ClipShelfSettings _settings;

    public ClipSorterTests()
    {
        _recycleBin = new FakeRecycleBin(_bin.Path);
        _sorter = new ClipSorter(_recycleBin);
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
    public void Moves_a_clip_into_a_new_video()
    {
        _sorter.MoveToVideo(_settings, AddClip(), " Genichiro ");

        Assert.False(Exists(Clip));
        Assert.Equal(3, new FileInfo(FullPath(Footage)).Length);
        Assert.Equal(["Genichiro"], ClipSorter.GetVideoNames(_settings, "Sekiro"));
    }

    [Fact]
    public void Undo_restores_the_clip_and_removes_the_new_folders()
    {
        _sorter.MoveToVideo(_settings, AddClip(), "Genichiro");
        _sorter.Undo();

        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Videos"));
        Assert.Null(_sorter.LastSorted);
    }

    [Fact]
    public void Undo_keeps_folders_that_already_existed()
    {
        Directory.CreateDirectory(FullPath("Sekiro/Videos/Genichiro/Footage"));

        _sorter.MoveToVideo(_settings, AddClip(), "Genichiro");
        _sorter.Undo();

        Assert.True(Exists("Sekiro/Videos/Genichiro/Footage"));
    }

    [Fact]
    public void Undo_keeps_new_folders_that_contain_other_files()
    {
        _sorter.MoveToVideo(_settings, AddClip(), "Genichiro");
        _library.AddFile("Sekiro/Videos/Genichiro/Thumbnail.jpg");
        _sorter.Undo();

        Assert.True(Exists(Clip));
        Assert.True(Exists("Sekiro/Videos/Genichiro/Thumbnail.jpg"));
    }

    [Fact]
    public void Undoes_several_steps_in_reverse_order()
    {
        var second = "Sekiro/Raw/second.mp4";
        _sorter.MoveToVideo(_settings, AddClip(), "Genichiro");
        _sorter.MoveToVideo(_settings, AddClip(second), "Genichiro");

        Assert.Equal("second.mp4", _sorter.Undo()?.FileName);
        Assert.True(Exists(second));
        Assert.True(Exists(Footage));

        _sorter.Undo();
        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Videos"));
        Assert.Null(_sorter.Undo());
    }

    [Fact]
    public void Keeps_and_restores_a_clip()
    {
        _sorter.MoveToKeep(_settings, AddClip());
        Assert.True(Exists("Sekiro/Keep/2026-01-01 10-00-00.mp4"));

        _sorter.Undo();
        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Keep"));
    }

    [Fact]
    public void Recycles_and_restores_a_clip()
    {
        _sorter.MoveToRecycleBin(AddClip());
        Assert.False(Exists(Clip));

        _sorter.Undo();
        Assert.Equal(3, new FileInfo(FullPath(Clip)).Length);
    }

    [Fact]
    public void Never_overwrites_a_file_when_moving()
    {
        _library.AddFile(Footage, size: 9);

        Assert.Throws<SortException>(() => _sorter.MoveToVideo(_settings, AddClip(), "Genichiro"));

        Assert.Equal(9, new FileInfo(FullPath(Footage)).Length);
        Assert.True(Exists(Clip));
        Assert.Null(_sorter.LastSorted);
    }

    [Fact]
    public void Never_overwrites_a_file_when_undoing()
    {
        _sorter.MoveToVideo(_settings, AddClip(), "Genichiro");
        _library.AddFile(Clip, size: 9);

        Assert.Throws<SortException>(() => _sorter.Undo());

        Assert.Equal(9, new FileInfo(FullPath(Clip)).Length);
        Assert.True(Exists(Footage));
        Assert.NotNull(_sorter.LastSorted);
    }

    [Fact]
    public void Skips_an_undo_that_is_no_longer_possible()
    {
        _sorter.MoveToKeep(_settings, AddClip("Sekiro/Raw/first.mp4"));
        _sorter.MoveToVideo(_settings, AddClip(), "Genichiro");
        File.Delete(FullPath(Footage));

        Assert.Throws<SortException>(() => _sorter.Undo());

        Assert.Equal("first.mp4", _sorter.Undo()?.FileName);
    }

    [Fact]
    public void Leaves_a_clip_alone_while_it_is_being_recorded()
    {
        var clip = AddClip();
        using var recorder = new FileStream(clip.FullPath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);

        Assert.Throws<SortException>(() => _sorter.MoveToVideo(_settings, clip, "Genichiro"));
        Assert.Throws<SortException>(() => _sorter.MoveToKeep(_settings, clip));
        Assert.Throws<SortException>(() => _sorter.MoveToRecycleBin(clip));

        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Videos"));
    }

    [Fact]
    public void Removes_new_folders_when_the_move_fails()
    {
        var clip = AddClip();
        using var reader = new FileStream(clip.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);

        Assert.Throws<SortException>(() => _sorter.MoveToVideo(_settings, clip, "Genichiro"));

        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Videos"));
    }

    [Fact]
    public void Reports_a_missing_clip()
    {
        var clip = AddClip();
        File.Delete(clip.FullPath);

        Assert.Throws<SortException>(() => _sorter.MoveToKeep(_settings, clip));
    }

    [Fact]
    public void Keeps_the_clip_when_recycling_fails()
    {
        _recycleBin.Fails = true;

        Assert.Throws<SortException>(() => _sorter.MoveToRecycleBin(AddClip()));

        Assert.True(Exists(Clip));
        Assert.Null(_sorter.LastSorted);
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
    public void Rejects_invalid_video_names(string name)
    {
        Assert.Throws<SortException>(() => _sorter.MoveToVideo(_settings, AddClip(), name));

        Assert.True(Exists(Clip));
        Assert.False(Exists("Sekiro/Videos"));
    }

    [Theory]
    [InlineData("Knightmare King Grimm - Ascended")]
    [InlineData("Mad Mew Mew (Pink)")]
    [InlineData("Boss #1 100% äöü & more")]
    [InlineData("Contra")]
    public void Accepts_normal_video_names(string name) => Assert.Null(VideoName.GetError(name));

    [Fact]
    public void Lists_no_videos_for_a_game_without_any() => Assert.Empty(ClipSorter.GetVideoNames(_settings, "Sekiro"));
}
