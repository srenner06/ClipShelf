namespace ClipShelf.Core;

public sealed class TransferQueue
{
    private readonly FileMover _mover;
    private readonly Lock _lock = new();
    private readonly List<Transfer> _active = [];
    private readonly List<Transfer> _failed = [];
    private bool _isRunning;

    public TransferQueue(FileMover mover)
    {
        _mover = mover;
    }

    public event Action? Changed;

    public event Action<Transfer>? Finished;

    public IReadOnlyList<Transfer> Active
    {
        get
        {
            lock (_lock)
                return _active.ToArray();
        }
    }

    public IReadOnlyList<Transfer> Failed
    {
        get
        {
            lock (_lock)
                return _failed.ToArray();
        }
    }

    public void Dismiss(Transfer transfer)
    {
        lock (_lock)
            _failed.Remove(transfer);

        Changed?.Invoke();
    }

    public bool Contains(string path) => Active.Any(t =>
        string.Equals(t.SourcePath, path, StringComparison.OrdinalIgnoreCase)
        || string.Equals(t.TargetPath, path, StringComparison.OrdinalIgnoreCase));

    public void Add(Transfer transfer)
    {
        lock (_lock)
        {
            _failed.RemoveAll(t => string.Equals(t.SourcePath, transfer.SourcePath, StringComparison.OrdinalIgnoreCase));
            _active.Add(transfer);
            if (!_isRunning)
            {
                _isRunning = true;
                _ = Task.Run(RunAsync);
            }
        }

        Changed?.Invoke();
    }

    public void Cancel(Transfer transfer)
    {
        lock (_lock)
        {
            if (!_active.Contains(transfer))
                return;

            if (transfer.State == TransferState.Waiting)
            {
                _active.Remove(transfer);
                transfer.State = TransferState.Cancelled;
            }
        }

        if (transfer.State == TransferState.Cancelled)
            Finish(transfer);
        else
            transfer.Cancel();
    }

    internal static void EnsureFolderIsThere(string folder)
    {
        if (!Directory.Exists(folder))
            throw new SortException($"{folder} can't be reached. Check that the drive is connected.");
    }

    internal void EnsureFree(string path)
    {
        if (File.Exists(path) || Contains(path))
            throw new SortException($"{Path.GetFileName(path)} already exists there. Nothing was moved.");
    }

    internal void EnsureCanMove(string path)
    {
        if (Contains(path))
            throw new SortException($"{Path.GetFileName(path)} is already being moved.");

        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new SortException($"{Path.GetFileName(path)} is no longer there. Refresh the list.", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new SortException($"{Path.GetFileName(path)} is in use. If it is still recording, stop the recording first.", ex);
        }
    }

    public Task StopAsync()
    {
        var active = Active;
        foreach (var transfer in active.Reverse())
            Cancel(transfer);

        return Task.WhenAll(active.Select(t => t.Completion));
    }

    private async Task RunAsync()
    {
        while (TakeNext() is { } transfer)
        {
            var state = await MoveAsync(transfer);
            lock (_lock)
            {
                _active.Remove(transfer);
                transfer.State = state;
                if (state == TransferState.Failed)
                    _failed.Add(transfer);
            }

            Finish(transfer);
        }
    }

    private Transfer? TakeNext()
    {
        lock (_lock)
        {
            var next = _active.FirstOrDefault();
            if (next is null)
                _isRunning = false;
            else
                next.State = TransferState.Running;

            return next;
        }
    }

    private async Task<TransferState> MoveAsync(Transfer transfer)
    {
        try
        {
            await _mover.MoveAsync(transfer.SourcePath, transfer.TargetPath, progress => ReportProgress(transfer, progress), transfer.CancellationToken);
            return TransferState.Completed;
        }
        catch (OperationCanceledException)
        {
            return TransferState.Cancelled;
        }
        catch (Exception ex)
        {
            transfer.Error = $"{transfer.FileName} could not be moved: {FileError.Describe(ex)}";
            transfer.IsBlocked = FileError.IsBlocked(ex);
            return TransferState.Failed;
        }
    }

    private void ReportProgress(Transfer transfer, double progress)
    {
        var percent = (int)(progress * 100);
        if (percent == transfer.Percent)
            return;

        transfer.Percent = percent;
        Changed?.Invoke();
    }

    private void Finish(Transfer transfer)
    {
        transfer.RunFinished();
        transfer.Complete();
        Finished?.Invoke(transfer);
        Changed?.Invoke();
    }
}
