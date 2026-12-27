using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Tests.Helpers;
using ClipShelf.Core.Updates;

namespace ClipShelf.Core.Tests.Updates;

public sealed class AppUpdaterTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly TransferQueue _transfers = new(new FileMover());
    private readonly FakeUpdateClient _client = new();
    private readonly AppUpdater _updater;

    public AppUpdaterTests()
    {
        _updater = new AppUpdater(_client, _transfers);
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task Finds_and_installs_an_update()
    {
        _client.Update = new AvailableUpdate("1.1.0", "Pins");
        var states = new List<UpdateState>();
        _updater.Changed += () => states.Add(_updater.State);

        await _updater.CheckAsync();
        Assert.Equal(("1.1.0", false), (_updater.Available?.Version, _client.IsRestarted));

        await _updater.InstallAsync();
        Assert.Equal((100, true), (_updater.DownloadPercent, _client.IsRestarted));
        Assert.Equal([UpdateState.Checking, UpdateState.Idle, UpdateState.Downloading, UpdateState.Downloading, UpdateState.Restarting], states);
    }

    [Fact]
    public async Task Does_nothing_without_an_update()
    {
        await _updater.CheckAsync();
        await _updater.InstallAsync();

        Assert.Null(_updater.Available);
        Assert.False(_client.IsRestarted);
    }

    [Fact]
    public async Task Does_not_look_for_updates_when_not_installed()
    {
        _client.IsInstalled = false;
        _client.Error = new HttpRequestException("offline");

        await _updater.CheckAsync();

        Assert.Equal(UpdateState.Idle, _updater.State);
    }

    [Fact]
    public async Task Can_try_again_after_an_error()
    {
        _client.Update = new AvailableUpdate("1.1.0", "");
        _client.Error = new HttpRequestException("offline");
        await Assert.ThrowsAsync<SortException>(_updater.CheckAsync);
        await _updater.TryCheckAsync();
        Assert.Null(_updater.Available);

        _client.Error = null;
        await _updater.CheckAsync();
        _client.Error = new IOException("disk full");
        await Assert.ThrowsAsync<SortException>(_updater.InstallAsync);
        Assert.Equal((UpdateState.Idle, false), (_updater.State, _client.IsRestarted));

        _client.Error = null;
        await _updater.InstallAsync();
        Assert.True(_client.IsRestarted);
    }

    [Fact]
    public async Task Waits_for_files_that_are_being_moved()
    {
        _client.Update = new AvailableUpdate("1.1.0", "");
        await _updater.CheckAsync();
        var path = _folder.AddFile("a.mp4", size: 1000);
        var targetPath = Path.Combine(_folder.Path, "b.mp4");
        var isMovedBeforeRestart = false;
        _client.Restarting += () => isMovedBeforeRestart = _transfers.Active.Count == 0 && File.Exists(targetPath);
        _client.Downloading += () => _transfers.Add(new Transfer(path, targetPath, false, _ => { }));

        await _updater.InstallAsync();

        Assert.True(isMovedBeforeRestart);
    }
}
