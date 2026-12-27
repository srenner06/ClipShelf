using ClipShelf.Core.Files;

namespace ClipShelf.Core.Library;

public sealed class LibraryWatcher : IDisposable
{
    private static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(700);
    private static readonly TimeSpan CheckAgainTime = TimeSpan.FromSeconds(2);

    private readonly Lock _lock = new();
    private readonly Lock _watchLock = new();
    private readonly Dictionary<string, FileSystemWatcher> _watchers = [];
    private readonly Timer _timer;
    private DateTime? _dueAt;

    public LibraryWatcher()
    {
        _timer = new Timer(_ => Announce());
    }

    public event Action? Changed;

    public void Watch(IReadOnlyList<string> folders)
    {
        if (!_watchLock.TryEnter())
            return;

        try
        {
            foreach (var (folder, watcher) in _watchers.Where(w => !w.Value.EnableRaisingEvents || !folders.Contains(w.Key)).ToArray())
            {
                watcher.Dispose();
                _watchers.Remove(folder);
            }

            foreach (var folder in folders.Where(f => !_watchers.ContainsKey(f)))
            {
                if (Create(folder) is { } watcher)
                    _watchers.Add(folder, watcher);
            }
        }
        finally
        {
            _watchLock.Exit();
        }
    }

    public void CheckAgainSoon() => Schedule(CheckAgainTime);

    public void Dispose()
    {
        if (_watchLock.TryEnter(TimeSpan.FromSeconds(1)))
        {
            foreach (var watcher in _watchers.Values)
                watcher.Dispose();

            _watchers.Clear();
            _watchLock.Exit();
        }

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
