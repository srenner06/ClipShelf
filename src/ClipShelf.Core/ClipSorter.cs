namespace ClipShelf.Core;

public sealed class ClipSorter
{
    private readonly IRecycleBin _recycleBin;
    private readonly TransferQueue _transfers;
    private readonly Lock _lock = new();
    private readonly List<SortedClip> _history = [];

    public ClipSorter(IRecycleBin recycleBin, TransferQueue transfers)
    {
        _recycleBin = recycleBin;
        _transfers = transfers;
    }

    public IReadOnlyList<SortedClip> LastSorted
    {
        get
        {
            lock (_lock)
                return _history.Where(c => c.Batch == _history.Last().Batch).ToArray();
        }
    }

    public static IReadOnlyList<string> GetProjectNames(ClipShelfSettings settings, string game)
    {
        var projects = new DirectoryInfo(Path.Combine(GameLibrary.GetFolder(settings, game), settings.ProjectsFolderName));
        if (!projects.Exists)
            return [];

        return projects
            .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = true })
            .OrderByDescending(p => FolderActivity.GetLastUsed(p.FullName, Path.Combine(p.FullName, settings.FootageFolderName)))
            .Select(p => p.Name)
            .ToArray();
    }

    public void MoveToProject(ClipShelfSettings settings, IReadOnlyList<Recording> recordings, string projectName)
    {
        if (ItemName.GetError(projectName) is { } error)
            throw new SortException(error);

        SortEach(recordings, (recording, batch) =>
        {
            var projectsFolder = Path.Combine(GameLibrary.GetFolder(settings, recording.Game), settings.ProjectsFolderName);
            var projectFolder = Path.Combine(projectsFolder, projectName.Trim());

            MoveTo(recording, batch, [projectsFolder, projectFolder, Path.Combine(projectFolder, settings.FootageFolderName)]);
        });
    }

    public void MoveToInbox(ClipShelfSettings settings, Recording recording) =>
        MoveTo(recording, Guid.NewGuid(), [Path.Combine(GameLibrary.GetFolder(settings, recording.Game), settings.InboxFolderName)]);

    public void MoveToUnused(ClipShelfSettings settings, IReadOnlyList<Recording> recordings) =>
        SortEach(recordings, (recording, batch) =>
        {
            switch (settings.UnusedClips)
            {
                case UnusedClips.RecycleBin:
                    Recycle(recording, batch);
                    break;
                case UnusedClips.OtherFolder:
                    MoveToOtherFolder(settings, recording, batch);
                    break;
                default:
                    MoveTo(recording, batch, [Path.Combine(GameLibrary.GetFolder(settings, recording.Game), settings.UnusedFolderName)]);
                    break;
            }
        });

    public void MoveToRecycleBin(IReadOnlyList<Recording> recordings) => SortEach(recordings, Recycle);

    public async Task<IReadOnlyList<UndoneClip>> UndoAsync()
    {
        var clips = LastSorted;
        var undone = new List<UndoneClip>();
        var failures = new List<SortException>();
        foreach (var clip in clips.Reverse())
        {
            try
            {
                undone.Add(await UndoAsync(clip));
            }
            catch (SortException ex)
            {
                failures.Add(ex);
            }
        }

        ThrowIfAny(failures, $"{undone.Count} of {clips.Count} clips were put back.", clips.Count);
        return undone;
    }

    private static void SortEach(IReadOnlyList<Recording> recordings, Action<Recording, Guid> sort)
    {
        var batch = Guid.NewGuid();
        var moved = 0;
        var failures = new List<SortException>();
        foreach (var recording in recordings)
        {
            try
            {
                sort(recording, batch);
                moved++;
            }
            catch (SortException ex)
            {
                failures.Add(ex);
                if (ex.IsBlocked)
                    break;
            }
        }

        ThrowIfAny(failures, $"{moved} of {recordings.Count} clips were moved.", recordings.Count);
    }

    private static void ThrowIfAny(List<SortException> failures, string summary, int total)
    {
        if (failures.Count == 0)
            return;

        var first = failures.First();
        throw total == 1 ? first : new SortException($"{summary} {first.Message}", first) { IsBlocked = failures.Any(f => f.IsBlocked) };
    }

    private void Recycle(Recording recording, Guid batch)
    {
        EnsureFinished(recording.FullPath);

        var recycledPath = Run(recording.FullPath, () => _recycleBin.Recycle(recording.FullPath));
        Remember(new SortedClip(batch, recording.FullPath, recycledPath, [], IsRecycled: true));
    }

    private async Task<UndoneClip> UndoAsync(SortedClip clip)
    {
        if (clip.Transfer is { } transfer)
        {
            _transfers.Cancel(transfer);
            await transfer.Completion;

            if (transfer.State != TransferState.Completed)
                return new UndoneClip(clip.OriginalPath, IsBack: true);

            EnsureOtherFolderIsThere(Path.GetDirectoryName(Path.GetDirectoryName(clip.CurrentPath))!);
        }

        if (!File.Exists(clip.CurrentPath))
        {
            Forget(clip);
            throw new SortException($"{clip.FileName} can't be restored because it was moved or deleted outside ClipShelf.");
        }

        if (File.Exists(clip.OriginalPath))
            throw new SortException($"{clip.FileName} can't be restored because a file with that name is there again.");

        if (clip.Transfer is not null)
        {
            Forget(clip);
            _transfers.Add(new Transfer(clip.CurrentPath, clip.OriginalPath, isUndo: true, t =>
            {
                if (t.State == TransferState.Completed)
                    DeleteIfEmpty(clip.CreatedFolders);
                else
                    Remember(clip);
            }));
            return new UndoneClip(clip.OriginalPath, IsBack: false);
        }

        Run(clip.OriginalPath, () =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(clip.OriginalPath)!);

            if (clip.IsRecycled)
                _recycleBin.Restore(clip.CurrentPath, clip.OriginalPath);
            else
                File.Move(clip.CurrentPath, clip.OriginalPath);

            return clip.OriginalPath;
        });

        Forget(clip);
        DeleteIfEmpty(clip.CreatedFolders);
        return new UndoneClip(clip.OriginalPath, IsBack: true);
    }

    private void Remember(SortedClip clip)
    {
        lock (_lock)
            _history.Add(clip);
    }

    private void Forget(SortedClip clip)
    {
        lock (_lock)
            _history.Remove(clip);
    }

    private void MoveToOtherFolder(ClipShelfSettings settings, Recording recording, Guid batch)
    {
        if (SettingsValidator.GetUnusedFolderError(settings) is { } error)
            throw new SortException(error);

        EnsureFinished(recording.FullPath);
        EnsureOtherFolderIsThere(settings.OtherUnusedFolder!);

        var folder = Path.Combine(settings.OtherUnusedFolder!, recording.Game);
        var target = Path.Combine(folder, recording.FileName);
        EnsureFree(target);

        SortedClip? clip = null;
        var transfer = new Transfer(recording.FullPath, target, isUndo: false, t =>
        {
            if (t.State == TransferState.Completed)
                return;

            Forget(clip!);
            DeleteIfEmpty(clip!.CreatedFolders);
        });
        clip = new SortedClip(batch, recording.FullPath, target, Directory.Exists(folder) ? [] : [folder], Transfer: transfer);

        Remember(clip);
        _transfers.Add(transfer);
    }

    private static void EnsureOtherFolderIsThere(string folder)
    {
        if (!Directory.Exists(folder))
            throw new SortException($"{folder} can't be reached. Check that the drive is connected.");
    }

    private void EnsureFree(string target)
    {
        if (File.Exists(target) || _transfers.Contains(target))
            throw new SortException($"{Path.GetFileName(target)} already exists there. Nothing was moved.");
    }

    private void MoveTo(Recording recording, Guid batch, IReadOnlyList<string> folders)
    {
        EnsureFinished(recording.FullPath);

        var target = Path.Combine(folders.Last(), recording.FileName);
        EnsureFree(target);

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

        Remember(new SortedClip(batch, recording.FullPath, target, createdFolders));
    }

    private void EnsureFinished(string path)
    {
        if (_transfers.Contains(path))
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

    private static string Run(string path, Func<string> action)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException($"{Path.GetFileName(path)} could not be moved", ex);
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
