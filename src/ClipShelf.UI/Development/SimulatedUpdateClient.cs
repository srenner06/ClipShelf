using ClipShelf.Core.Updates;

namespace ClipShelf.UI.Development;

internal sealed class SimulatedUpdateClient : IUpdateClient
{
    private const string Notes = "- New: This update is only simulated\n- Fixed: Nothing gets installed";

    public string CurrentVersion => "0.0.0-dev";

    public bool IsInstalled { get; private set; }

    public bool HasUpdate { get; private set; }

    public async Task ChangeAsync(AppUpdater updater, bool hasUpdate)
    {
        HasUpdate = hasUpdate;
        IsInstalled = true;
        try
        {
            await updater.CheckAsync();
        }
        finally
        {
            IsInstalled = false;
        }
    }

    public Task<AvailableUpdate?> FindAsync() => Task.FromResult(HasUpdate ? new AvailableUpdate("99.0.0", Notes) : null);

    public async Task DownloadAsync(Action<int> reportPercent)
    {
        for (var percent = 0; percent <= 100; percent += 4)
        {
            reportPercent(percent);
            await Task.Delay(100);
        }
    }

    public void InstallAndRestart() => throw new InvalidOperationException("This update is only simulated.");
}
