using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Library;

public sealed class LibraryWatcherTests : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly TemporaryFolder _library = new();
    private readonly LibraryWatcher _watcher = new();
    private readonly SemaphoreSlim _changes = new(0);

    public LibraryWatcherTests()
    {
        _watcher.Changed += () => _changes.Release();
        _watcher.Watch(_library.Path);
    }

    public void Dispose()
    {
        _watcher.Dispose();
        _changes.Dispose();
        _library.Dispose();
    }

    private Task<bool> WaitForChangeAsync(TimeSpan time) => _changes.WaitAsync(time, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Announces_new_recordings()
    {
        _library.AddFile("Sekiro/Raw/a.mp4");
        Assert.True(await WaitForChangeAsync(Patience));
    }

    [Fact]
    public async Task Announces_overwritten_files()
    {
        var file = _library.AddFile("Sekiro/Projects/Owl/Owl.mov");
        Assert.True(await WaitForChangeAsync(Patience));
        while (await WaitForChangeAsync(TimeSpan.FromSeconds(3)))
        {
        }

        using (var stream = new FileStream(file, FileMode.Open, FileAccess.Write, FileShare.Read))
            stream.WriteByte(1);

        Assert.True(await WaitForChangeAsync(Patience));
    }

    [Fact]
    public async Task Ignores_its_own_folder_check()
    {
        Assert.True(FolderCheck.CanWrite(_library.Path));
        Assert.False(await WaitForChangeAsync(TimeSpan.FromSeconds(1.5)));
    }

    [Fact]
    public async Task Checks_again_when_asked()
    {
        _watcher.CheckAgainSoon();
        Assert.True(await WaitForChangeAsync(Patience));
    }

    [Fact]
    public void Accepts_a_missing_folder() => _watcher.Watch(Path.Combine(_library.Path, "gone"));

    [Fact]
    public void Notices_that_a_recording_is_still_being_written()
    {
        var file = _library.AddFile("Sekiro/Raw/a.mp4");
        var recording = new Recording(file, "Sekiro", DateTime.Now, 0);

        using (new FileStream(file, FileMode.Open, FileAccess.Write, FileShare.Read))
            Assert.True(MediaFiles.IsBeingWritten(recording));

        Assert.False(MediaFiles.IsBeingWritten(recording));
    }
}
