using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Files;

public sealed class FileMoverTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly FileMover _mover = new((_, _) => false);
    private readonly byte[] _content = new byte[9_000_000];
    private readonly string _source;
    private readonly string _target;

    public FileMoverTests()
    {
        new Random(1).NextBytes(_content);
        _source = _folder.AddFile("source/clip.mp4");
        _target = Path.Combine(_folder.Path, "target", "clip.mp4");
        File.WriteAllBytes(_source, _content);
    }

    private string Partial => _target + FileMover.PartialExtension;

    public void Dispose() => _folder.Dispose();

    private Task MoveAsync(Action<double>? reportProgress = null, CancellationToken? cancellationToken = null) =>
        _mover.MoveAsync(_source, _target, reportProgress ?? (_ => { }), cancellationToken ?? TestContext.Current.CancellationToken);

    private void AssertNothingMoved()
    {
        Assert.Equal(_content, File.ReadAllBytes(_source));
        Assert.False(File.Exists(Partial));
    }

    [Fact]
    public async Task Copies_to_another_drive_and_removes_the_original()
    {
        var date = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var created = date.AddHours(-1);
        File.SetLastWriteTimeUtc(_source, date);
        File.SetCreationTimeUtc(_source, created);
        var progress = new List<double>();

        await MoveAsync(progress.Add);

        Assert.Equal(_content, File.ReadAllBytes(_target));
        Assert.Equal(date, File.GetLastWriteTimeUtc(_target));
        Assert.Equal(created, File.GetCreationTimeUtc(_target));
        Assert.False(File.Exists(_source));
        Assert.False(File.Exists(Partial));
        Assert.Equal(progress.Order(), progress);
        Assert.Equal(1, progress.Last());
    }

    [Fact]
    public async Task Moves_away_from_a_network_drive()
    {
        var networkSource = $@"\\localhost\{_source.Replace(":", "$")}";
        Assert.SkipUnless(File.Exists(networkSource), "This PC doesn't share its drives.");

        await _mover.MoveAsync(networkSource, _target, _ => { }, TestContext.Current.CancellationToken);

        Assert.Equal(_content, File.ReadAllBytes(_target));
        Assert.False(File.Exists(_source));
    }

    [Fact]
    public async Task Copies_an_empty_file()
    {
        File.WriteAllBytes(_source, []);

        await MoveAsync();

        Assert.Equal(0, new FileInfo(_target).Length);
        Assert.False(File.Exists(_source));
    }

    [Fact]
    public async Task Moves_on_the_same_drive()
    {
        await new FileMover().MoveAsync(_source, _target, _ => { }, CancellationToken.None);

        Assert.Equal(_content, File.ReadAllBytes(_target));
        Assert.False(File.Exists(_source));
    }

    [Fact]
    public async Task Keeps_the_original_when_the_copy_is_damaged()
    {
        await Assert.ThrowsAsync<IOException>(() => MoveAsync(progress =>
        {
            if (progress == 0.5)
            {
                using var stream = File.OpenWrite(Partial);
                stream.WriteByte((byte)(_content[0] ^ 1));
            }
        }));

        AssertNothingMoved();
        Assert.False(File.Exists(_target));
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(0.6)]
    public async Task Keeps_the_original_when_cancelled(double cancelAt)
    {
        using var cancellation = new CancellationTokenSource();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => MoveAsync(progress =>
        {
            if (progress >= cancelAt)
                cancellation.Cancel();
        }, cancellation.Token));

        AssertNothingMoved();
        Assert.False(File.Exists(_target));
    }

    [Fact]
    public async Task Reports_a_missing_original()
    {
        File.Delete(_source);

        await Assert.ThrowsAsync<IOException>(() => MoveAsync());

        Assert.False(File.Exists(_target));
    }

    [Fact]
    public async Task Never_overwrites_a_file()
    {
        _folder.AddFile("target/clip.mp4", size: 9);

        await Assert.ThrowsAsync<IOException>(() => MoveAsync());

        AssertNothingMoved();
        Assert.Equal(9, new FileInfo(_target).Length);
    }

    [Fact]
    public async Task Never_overwrites_a_file_that_appears_while_copying()
    {
        await Assert.ThrowsAsync<IOException>(() => MoveAsync(progress =>
        {
            if (progress == 0.5)
                _folder.AddFile("target/clip.mp4", size: 9);
        }));

        AssertNothingMoved();
        Assert.Equal(9, new FileInfo(_target).Length);
    }

    [Fact]
    public async Task Removes_the_copy_when_the_original_cannot_be_deleted()
    {
        File.SetAttributes(_source, FileAttributes.ReadOnly);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => MoveAsync());

        File.SetAttributes(_source, FileAttributes.Normal);
        AssertNothingMoved();
        Assert.False(File.Exists(_target));
    }

    [Fact]
    public async Task Replaces_a_leftover_of_an_interrupted_copy()
    {
        _folder.AddFile("target/clip.mp4" + FileMover.PartialExtension, size: 20_000_000);

        await MoveAsync();

        Assert.Equal(_content, File.ReadAllBytes(_target));
    }

    [Fact]
    public void Deletes_only_leftovers()
    {
        var leftover = _folder.AddFile("backup/Sekiro/a.mp4" + FileMover.PartialExtension);
        var returning = _folder.AddFile("library/Sekiro/Raw/b.mp4" + FileMover.PartialExtension);
        var clip = _folder.AddFile("backup/Sekiro/a.mp4");

        FileMover.DeleteLeftovers(new ClipShelfSettings
        {
            LibraryFolder = Path.Combine(_folder.Path, "library"),
            ArchiveFolder = Path.Combine(_folder.Path, "backup"),
        });

        Assert.False(File.Exists(leftover));
        Assert.False(File.Exists(returning));
        Assert.True(File.Exists(clip));
    }
}
