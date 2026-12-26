namespace ClipShelf.Core;

public sealed class ClipSorter
{
    private readonly IRecycleBin _recycleBin;
    private readonly Stack<SortedClip> _history = new();

    public ClipSorter(IRecycleBin recycleBin)
    {
        _recycleBin = recycleBin;
    }

    public SortedClip? LastSorted => _history.TryPeek(out var clip) ? clip : null;

    public static IReadOnlyList<string> GetVideoNames(ClipShelfSettings settings, string game)
    {
        var videos = new DirectoryInfo(Path.Combine(GetGameFolder(settings, game), settings.VideosFolderName));
        if (!videos.Exists)
            return [];

        return videos
            .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = true })
            .OrderByDescending(v => v.LastWriteTimeUtc)
            .Select(v => v.Name)
            .ToArray();
    }

    public void MoveToVideo(ClipShelfSettings settings, Recording recording, string videoName)
    {
        if (VideoName.GetError(videoName) is { } error)
            throw new SortException(error);

        var gameFolder = GetGameFolder(settings, recording.Game);
        var videosFolder = Path.Combine(gameFolder, settings.VideosFolderName);
        var videoFolder = Path.Combine(videosFolder, videoName.Trim());

        MoveTo(recording, [videosFolder, videoFolder, Path.Combine(videoFolder, settings.FootageFolderName)]);
    }

    public void MoveToKeep(ClipShelfSettings settings, Recording recording) =>
        MoveTo(recording, [Path.Combine(GetGameFolder(settings, recording.Game), settings.KeepFolderName)]);

    public void MoveToRecycleBin(Recording recording)
    {
        EnsureFinished(recording.FullPath);

        var recycledPath = Run(recording.FullPath, () => _recycleBin.Recycle(recording.FullPath));
        _history.Push(new SortedClip(recording.FullPath, recycledPath, [], IsRecycled: true));
    }

    public SortedClip? Undo()
    {
        if (!_history.TryPeek(out var clip))
            return null;

        if (!File.Exists(clip.CurrentPath))
        {
            _history.Pop();
            throw new SortException($"{clip.FileName} can't be restored because it was moved or deleted outside ClipShelf.");
        }

        if (File.Exists(clip.OriginalPath))
            throw new SortException($"{clip.FileName} can't be restored because a file with that name is there again.");

        Run(clip.OriginalPath, () =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(clip.OriginalPath)!);

            if (clip.IsRecycled)
                _recycleBin.Restore(clip.CurrentPath, clip.OriginalPath);
            else
                File.Move(clip.CurrentPath, clip.OriginalPath);

            return clip.OriginalPath;
        });

        _history.Pop();
        DeleteIfEmpty(clip.CreatedFolders);
        return clip;
    }

    private static string GetGameFolder(ClipShelfSettings settings, string game) =>
        Path.Combine(settings.LibraryFolder ?? throw new SortException("Choose a recordings folder first."), game);

    private void MoveTo(Recording recording, IReadOnlyList<string> folders)
    {
        EnsureFinished(recording.FullPath);

        var target = Path.Combine(folders.Last(), recording.FileName);
        if (File.Exists(target))
            throw new SortException($"{recording.FileName} already exists there. Nothing was moved.");

        var createdFolders = folders.Where(f => !Directory.Exists(f)).ToArray();
        try
        {
            Run(recording.FullPath, () =>
            {
                Directory.CreateDirectory(folders.Last());
                File.Move(recording.FullPath, target);
                return target;
            });
        }
        catch
        {
            DeleteIfEmpty(createdFolders);
            throw;
        }

        _history.Push(new SortedClip(recording.FullPath, target, createdFolders, IsRecycled: false));
    }

    private static void EnsureFinished(string path)
    {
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

    private static string Run(string path, Func<string> action)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new SortException($"{Path.GetFileName(path)} could not be moved: {ex.Message}", ex);
        }
    }

    private static void DeleteIfEmpty(IReadOnlyList<string> folders)
    {
        foreach (var folder in folders.Reverse())
        {
            try
            {
                Directory.Delete(folder);
            }
            catch (IOException)
            {
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }
        }
    }
}
