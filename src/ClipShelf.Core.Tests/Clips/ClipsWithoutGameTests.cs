using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Moments;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Clips;

public sealed class ClipsWithoutGameTests : IDisposable
{
    private static readonly Moment Moment = new(TimeSpan.FromSeconds(30), "good part");

    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _other = new();
    private readonly TransferQueue _transfers;
    private readonly ClipSorter _sorter;
    private readonly ClipShelfSettings _settings;

    public ClipsWithoutGameTests()
    {
        _transfers = new TransferQueue(new FileMover((_, targetPath) => targetPath.StartsWith(_library.Path, StringComparison.Ordinal)));
        _sorter = new ClipSorter(new FakeRecycleBin(Path.Combine(_other.Path, "bin")), _transfers);
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
        _library.AddFile("a.mp4", 3);
    }

    public void Dispose()
    {
        _library.Dispose();
        _other.Dispose();
    }

    private IReadOnlyList<Recording> Clips => InboxScanner.FindClipsWithoutGame(_library.Path);

    private string GetPath(string path) => Path.Combine(_library.Path, path);

    private string[] Entries() => Directory
        .GetFileSystemEntries(_library.Path, "*", SearchOption.AllDirectories)
        .Select(e => Path.GetRelativePath(_library.Path, e).Replace('\\', '/'))
        .Order(StringComparer.Ordinal)
        .ToArray();

    [Fact]
    public async Task Go_to_a_new_game_with_their_moments_and_back()
    {
        MomentStore.Add(_library.Path, "a.mp4", Moment);

        _sorter.MoveToProject(_settings, GameLibrary.AssignGame(_settings, Clips, " Sekiro "), "Genichiro");

        Assert.True(File.Exists(GetPath("Sekiro/Projects/Genichiro/Footage/a.mp4")));
        Assert.Equal([Moment], MomentStore.Load(GetPath("Sekiro"), "a.mp4"));
        Assert.False(File.Exists(GetPath(MomentStore.FileName)));

        await _sorter.UndoAsync();

        Assert.Equal(["a.mp4", MomentStore.FileName], Entries());
        Assert.Equal([Moment], MomentStore.Load(_library.Path, "a.mp4"));
    }

    [Fact]
    public void Keep_the_moments_of_other_clips()
    {
        MomentStore.Add(_library.Path, "a.mp4", Moment);
        MomentStore.Add(_library.Path, "b.mp4", Moment);
        Directory.CreateDirectory(GetPath("Sekiro"));
        MomentStore.Add(GetPath("Sekiro"), "c.mp4", Moment);

        _sorter.MoveToUnused(_settings, GameLibrary.AssignGame(_settings, Clips, "sekiro"));

        Assert.True(File.Exists(GetPath("Sekiro/Unused/a.mp4")));
        Assert.Equal([Moment], MomentStore.Load(_library.Path, "b.mp4"));
        Assert.Equal([Moment], MomentStore.Load(GetPath("Sekiro"), "a.mp4"));
        Assert.Equal([Moment], MomentStore.Load(GetPath("Sekiro"), "c.mp4"));
    }

    [Fact]
    public void Use_the_name_of_an_existing_game()
    {
        Directory.CreateDirectory(GetPath("Sekiro"));

        Assert.Equal("Sekiro", GameLibrary.AssignGame(_settings, Clips, "SEKIRO ").Single().Game);
        Assert.Equal(["Sekiro"], GameLibrary.GetChoices(_settings).Select(g => g.Name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("a/b")]
    public void Refuse_an_invalid_game(string game) =>
        Assert.Throws<SortException>(() => GameLibrary.AssignGame(_settings, Clips, game));

    [Theory]
    [InlineData(UnusedClips.GameFolder)]
    [InlineData(UnusedClips.Archive)]
    public void Stay_where_they_are_until_a_game_is_chosen(UnusedClips unusedClips)
    {
        var settings = _settings with { UnusedClips = unusedClips, ArchiveFolder = _other.Path };

        Assert.Throws<SortException>(() => _sorter.MoveToProject(settings, Clips, "Genichiro"));
        Assert.Throws<SortException>(() => _sorter.MoveToUnused(settings, Clips));

        Assert.Equal(["a.mp4"], Entries());
    }

    [Fact]
    public async Task Need_no_game_for_the_recycle_bin()
    {
        _sorter.MoveToUnused(_settings with { UnusedClips = UnusedClips.Delete }, Clips);
        Assert.Empty(Entries());

        await _sorter.UndoAsync();
        Assert.Equal(["a.mp4"], Entries());
    }

    [Fact]
    public async Task Go_to_the_archive_of_the_chosen_game()
    {
        var settings = _settings with { UnusedClips = UnusedClips.Archive, ArchiveFolder = _other.Path };

        _sorter.MoveToUnused(settings, GameLibrary.AssignGame(settings, Clips, "Sekiro"));
        await Task.WhenAll(_transfers.Active.Select(t => t.Completion));

        Assert.True(File.Exists(Path.Combine(_other.Path, "Sekiro", "a.mp4")));
        Assert.Equal(["Sekiro"], Entries());
    }
}
