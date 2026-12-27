using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;

namespace ClipShelf.Core.Updates;

public sealed class AppUpdater
{
    private readonly IUpdateClient _client;
    private readonly TransferQueue _transfers;
    private readonly Lock _lock = new();

    public AppUpdater(IUpdateClient client, TransferQueue transfers)
    {
        _client = client;
        _transfers = transfers;
    }

    public event Action? Changed;

    public string CurrentVersion => _client.CurrentVersion;

    public bool IsInstalled => _client.IsInstalled;

    public UpdateState State { get; private set; }

    public AvailableUpdate? Available { get; private set; }

    public int DownloadPercent { get; private set; }

    public async Task CheckAsync()
    {
        if (!IsInstalled || !TryStart(UpdateState.Checking))
            return;

        try
        {
            Available = await _client.FindAsync();
        }
        catch (Exception ex)
        {
            throw new SortException(Texts.UpdateCheckFailed.With(ex.Message), ex);
        }
        finally
        {
            Change(UpdateState.Idle);
        }
    }

    public async Task TryCheckAsync()
    {
        try
        {
            await CheckAsync();
        }
        catch (SortException)
        {
        }
    }

    public async Task InstallAsync()
    {
        if (Available is null || !TryStart(UpdateState.Downloading))
            return;

        try
        {
            await _client.DownloadAsync(ReportPercent);
            await WaitForTransfersAsync();
            Change(UpdateState.Restarting);
            _client.InstallAndRestart();
        }
        catch (Exception ex)
        {
            Change(UpdateState.Idle);
            throw new SortException(Texts.UpdateNotInstalled.With(ex.Message), ex);
        }
    }

    private bool TryStart(UpdateState state)
    {
        lock (_lock)
        {
            if (State != UpdateState.Idle)
                return false;

            DownloadPercent = 0;
            State = state;
        }

        Changed?.Invoke();
        return true;
    }

    private async Task WaitForTransfersAsync()
    {
        while (_transfers.Active is { Count: > 0 } active)
        {
            Change(UpdateState.WaitingForTransfers);
            await Task.WhenAll(active.Select(t => t.Completion));
        }
    }

    private void ReportPercent(int percent)
    {
        if (percent == DownloadPercent)
            return;

        DownloadPercent = percent;
        Changed?.Invoke();
    }

    private void Change(UpdateState state)
    {
        State = state;
        Changed?.Invoke();
    }
}
