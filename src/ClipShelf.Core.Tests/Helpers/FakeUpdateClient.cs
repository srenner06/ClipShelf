using ClipShelf.Core.Updates;

namespace ClipShelf.Core.Tests.Helpers;

internal sealed class FakeUpdateClient : IUpdateClient
{
    public event Action? Downloading;

    public event Action? Restarting;

    public string CurrentVersion => "1.0.0";

    public bool IsInstalled { get; set; } = true;

    public AvailableUpdate? Update { get; set; }

    public Exception? Error { get; set; }

    public bool IsRestarted { get; private set; }

    public Task<AvailableUpdate?> FindAsync() => Error is null ? Task.FromResult(Update) : Task.FromException<AvailableUpdate?>(Error);

    public Task DownloadAsync(Action<int> reportPercent)
    {
        if (Error is not null)
            return Task.FromException(Error);

        Downloading?.Invoke();
        reportPercent(100);
        return Task.CompletedTask;
    }

    public void InstallAndRestart()
    {
        Restarting?.Invoke();
        IsRestarted = true;
    }
}
