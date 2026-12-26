namespace ClipShelf.Core;

public sealed class LibraryWatcher : IDisposable
{
    private static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(700);
    private static readonly TimeSpan CheckAgainTime = TimeSpan.FromSeconds(2);

    private readonly Lock _lock = new();
    private readonly Timer _timer;
    private FileSystemWatcher? _watcher;
    private bool _isScheduled;

    public LibraryWatcher()
    {
        _timer = new Timer(_ => Announce());
    }

    public event Action? Changed;

    public void Watch(string folder)
    {
        lock (_lock)
        {
            if (_watcher is { EnableRaisingEvents: true } && _watcher.Path == folder)
                return;

            _watcher?.Dispose();
            _watcher = Create(folder);
        }
    }

    public void CheckAgainSoon() => Schedule(CheckAgainTime);

    public void Dispose()
    {
        lock (_lock)
            _watcher?.Dispose();

        _timer.Dispose();
    }

    private FileSystemWatcher? Create(string folder)
    {
        FileSystemWatcher? watcher = null;
        try
        {
            watcher = new FileSystemWatcher(folder)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName,
            };
            watcher.Created += OnChanged;
            watcher.Deleted += OnChanged;
            watcher.Renamed += OnChanged;
            watcher.Error += OnError;
            watcher.EnableRaisingEvents = true;
            return watcher;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            watcher?.Dispose();
            return null;
        }
    }

    private void OnChanged(object sender, FileSystemEventArgs args)
    {
        if (!Path.GetFileName(args.FullPath).StartsWith(FolderCheck.ProbePrefix, StringComparison.Ordinal))
            Schedule(SettleTime);
    }

    private void OnError(object sender, ErrorEventArgs args)
    {
        if (args.GetException() is InternalBufferOverflowException)
            Schedule(SettleTime);
    }

    private void Schedule(TimeSpan delay)
    {
        lock (_lock)
        {
            if (_isScheduled)
                return;

            _isScheduled = true;
            _timer.Change(delay, Timeout.InfiniteTimeSpan);
        }
    }

    private void Announce()
    {
        lock (_lock)
            _isScheduled = false;

        Changed?.Invoke();
    }
}
