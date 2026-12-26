namespace ClipShelf.Core;

public interface IUpdateClient
{
    string CurrentVersion { get; }

    bool IsInstalled { get; }

    Task<AvailableUpdate?> FindAsync();

    Task DownloadAsync(Action<int> reportPercent);

    void InstallAndRestart();
}
