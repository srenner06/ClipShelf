using ClipShelf.Core.Files;

namespace ClipShelf.Core.Library;

public sealed class LibraryWatcher : IDisposable
{
    private static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(700);
    private static readonly TimeSpan CheckAgainTime = TimeSpan.FromSeconds(2);

    private readonly Lock _lock = new();
    private readonly Timer _timer;
    private FileSystemWatcher? _watcher;
    private DateTime? _dueAt;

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
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite,
            };
            watcher.Created += OnListChanged;
            watcher.Deleted += OnListChanged;
            watcher.Renamed += OnListChanged;
            watcher.Changed += OnContentChanged;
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

    private void OnListChanged(object sender, FileSystemEventArgs args) => Schedule(args, SettleTime);

    private void OnContentChanged(object sender, FileSystemEventArgs args) => Schedule(args, CheckAgainTime);

    private void Schedule(FileSystemEventArgs args, TimeSpan delay)
    {
        if (!Path.GetFileName(args.FullPath).StartsWith(FolderCheck.ProbePrefix, StringComparison.Ordinal))
            Schedule(delay);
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
            var dueAt = DateTime.UtcNow + delay;
            if (_dueAt <= dueAt)
                return;

            _dueAt = dueAt;
            _timer.Change(delay, Timeout.InfiniteTimeSpan);
        }
    }

    private void Announce()
    {
        lock (_lock)
            _dueAt = null;

        Changed?.Invoke();
    }
}
