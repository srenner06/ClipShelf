using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Moments;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Clips;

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
            var gameFolder = GetGameFolder(settings, recording);
            var projectsFolder = Path.Combine(gameFolder, settings.ProjectsFolderName);
            var projectFolder = Path.Combine(projectsFolder, projectName.Trim());

            MoveTo(settings, recording, batch, gameFolder, [projectsFolder, projectFolder, Path.Combine(projectFolder, settings.FootageFolderName)]);
        });
    }

    public void MoveToInbox(ClipShelfSettings settings, IReadOnlyList<Recording> recordings) =>
        SortEach(recordings, (recording, batch) =>
        {
            var gameFolder = GameLibrary.GetFolder(settings, recording.Game);
            MoveTo(settings, recording, batch, gameFolder, [recording.HasGame ? Path.Combine(gameFolder, settings.InboxFolderName) : gameFolder]);
        });

    public void MoveToUnused(ClipShelfSettings settings, IReadOnlyList<Recording> recordings) =>
        SortEach(recordings, (recording, batch) =>
        {
            switch (settings.UnusedClips)
            {
                case UnusedClips.Delete:
                    Delete(recording, batch, settings.DeletesPermanently);
                    break;
                case UnusedClips.Archive:
                    MoveToArchive(settings, recording, batch);
                    break;
                default:
                    var gameFolder = GetGameFolder(settings, recording);
                    MoveTo(settings, recording, batch, gameFolder, [Path.Combine(gameFolder, settings.UnusedFolderName)]);
                    break;
            }
        });

    public void Delete(IReadOnlyList<Recording> recordings, bool isPermanent) =>
        SortEach(recordings, (recording, batch) => Delete(recording, batch, isPermanent), Texts.ClipsDeleted);

    public void Add(IReadOnlyList<Recording> videos, string targetFolder, bool keepsOriginals) =>
        SortEach(videos, (video, batch) =>
        {
            var target = Path.Combine(targetFolder, video.FileName);
            Queue(new SortedClip(batch, video.FullPath, target, Directory.Exists(targetFolder) ? [] : [targetFolder], IsCopy: keepsOriginals));
        });

    public Task<IReadOnlyList<UndoneClip>> UndoAsync() => UndoAsync(LastSorted);

    public Task<IReadOnlyList<UndoneClip>> UndoAsync(Guid batch)
    {
        SortedClip[] clips;
        lock (_lock)
            clips = _history.Where(c => c.Batch == batch).ToArray();

        return UndoAsync(clips);
    }

    private async Task<IReadOnlyList<UndoneClip>> UndoAsync(IReadOnlyList<SortedClip> clips)
    {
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

        ThrowIfAny(failures, Texts.ClipsPutBack.With(undone.Count, clips.Count), clips.Count);
        return undone;
    }

    internal void ChangePath(string oldPath, string newPath)
    {
        lock (_lock)
        {
            var index = _history.FindLastIndex(c => string.Equals(c.CurrentPath, oldPath, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
                return;

            var clip = _history[index];
            _history[index] = clip with
            {
                CurrentPath = newPath,
                OriginalPath = clip.IsCopy ? clip.OriginalPath : Path.Combine(Path.GetDirectoryName(clip.OriginalPath)!, Path.GetFileName(newPath)),
            };
        }
    }

    private static void SortEach(IReadOnlyList<Recording> recordings, Action<Recording, Guid> sort, string? summary = null)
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

        ThrowIfAny(failures, (summary ?? Texts.ClipsMoved).With(moved, recordings.Count), recordings.Count);
    }

    private static void ThrowIfAny(List<SortException> failures, string summary, int clipCount)
    {
        if (failures.Count == 0)
            return;

        var firstFailure = failures.First();
        throw clipCount == 1 ? firstFailure : new SortException($"{summary} {firstFailure.Message}", firstFailure)
        {
            IsBlocked = failures.Any(f => f.IsBlocked),
            HasNoRecycleBin = failures.Any(f => f.HasNoRecycleBin),
        };
    }

    private void Delete(Recording recording, Guid batch, bool isPermanent)
    {
        _transfers.EnsureCanMove(recording.FullPath);

        if (isPermanent)
        {
            Run(recording.FullPath, () =>
            {
                File.Delete(recording.FullPath);
                return recording.FullPath;
            }, Texts.ClipNotDeleted);
            return;
        }

        var recycledPath = Run(recording.FullPath, () => _recycleBin.Recycle(recording.FullPath), Texts.ClipNotDeleted);
        Remember(new SortedClip(batch, recording.FullPath, recycledPath, [], IsRecycled: true));
    }

    private async Task<UndoneClip> UndoAsync(SortedClip clip)
    {
        if (clip.Transfer is { } transfer)
        {
            _transfers.Cancel(transfer);
            await transfer.Completion;

            if (transfer.State != TransferState.Completed)
                return new UndoneClip(clip.OriginalPath, IsBack: true, clip.IsCopy);

            TransferQueue.EnsureFolderIsThere(Path.GetDirectoryName(Path.GetDirectoryName(clip.CurrentPath))!);
        }

        if (!File.Exists(clip.CurrentPath))
        {
            Forget(clip);
            throw new SortException(Texts.RestoreGone.With(clip.FileName));
        }

        if (clip.IsCopy)
        {
            RemoveCopy(clip);
            return new UndoneClip(clip.OriginalPath, IsBack: true, IsCopy: true);
        }

        if (File.Exists(clip.OriginalPath))
            throw new SortException(Texts.RestoreExists.With(clip.FileName));

        if (clip.Transfer is not null)
        {
            Forget(clip);
            _transfers.Add(new Transfer(clip.CurrentPath, clip.OriginalPath, isUndo: true, t =>
            {
                if (t.State != TransferState.Completed)
                {
                    Remember(clip);
                    return;
                }

                TryMoveMoments(clip.Moments?.TargetFolder, clip.Moments?.SourceFolder, clip.FileName);
                FolderActivity.DeleteIfEmpty(clip.CreatedFolders);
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
        if (clip.Moments is { } moments)
            MomentStore.Move(moments.TargetFolder, moments.SourceFolder, clip.FileName);

        FolderActivity.DeleteIfEmpty(clip.CreatedFolders);
        return new UndoneClip(clip.OriginalPath, IsBack: true);
    }

    private void RemoveCopy(SortedClip clip)
    {
        var original = new FileInfo(clip.OriginalPath);
        var copy = new FileInfo(clip.CurrentPath);
        if (!original.Exists || original.Length != copy.Length)
        {
            Forget(clip);
            throw new SortException(Texts.CopyKept.With(clip.FileName));
        }

        Run(clip.CurrentPath, () =>
        {
            copy.Delete();
            return clip.CurrentPath;
        }, Texts.ClipNotDeleted);
        Forget(clip);
        FolderActivity.DeleteIfEmpty(clip.CreatedFolders);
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

    private void MoveToArchive(ClipShelfSettings settings, Recording recording, Guid batch)
    {
        if (SettingsValidator.GetUnusedFolderError(settings) is { } error)
            throw new SortException(error);

        if (!recording.HasGame)
            throw new SortException(Texts.ChooseGameFirst);

        _transfers.EnsureCanMove(recording.FullPath);
        TransferQueue.EnsureFolderIsThere(settings.ArchiveFolder!);

        var folder = Path.Combine(settings.ArchiveFolder!, recording.Game);
        var target = Path.Combine(folder, recording.FileName);
        _transfers.EnsureFree(target);

        var gameFolder = GameLibrary.GetFolder(settings, recording.Game);
        var createdFolders = new[] { gameFolder, folder }.Where(f => !Directory.Exists(f)).ToArray();
        Run(recording.FullPath, () => Directory.CreateDirectory(gameFolder).FullName);
        Queue(new SortedClip(batch, recording.FullPath, target, createdFolders, Moments: GetMomentMove(settings, recording, gameFolder)));
    }

    private static MomentMove? GetMomentMove(ClipShelfSettings settings, Recording recording, string gameFolder)
    {
        var momentsFolder = ClipOrigin.GetMomentsFolder(settings, recording.FullPath);
        return string.Equals(momentsFolder, gameFolder, StringComparison.OrdinalIgnoreCase) ? null : new MomentMove(momentsFolder, gameFolder);
    }

    private void Queue(SortedClip clip)
    {
        SortedClip? queued = null;
        var transfer = new Transfer(clip.OriginalPath, clip.CurrentPath, isUndo: false, t =>
        {
            if (t.State == TransferState.Completed)
            {
                TryMoveMoments(clip.Moments?.SourceFolder, clip.Moments?.TargetFolder, clip.FileName);
                return;
            }

            Forget(queued!);
            FolderActivity.DeleteIfEmpty(clip.CreatedFolders);
        })
        {
            KeepsSource = clip.IsCopy,
            NeedsOwnCopy = clip.IsCopy,
        };
        queued = clip with { Transfer = transfer };

        Remember(queued);
        _transfers.Add(transfer);
    }

    private static void TryMoveMoments(string? sourceFolder, string? targetFolder, string clipName)
    {
        if (sourceFolder is null || targetFolder is null)
            return;

        try
        {
            MomentStore.Move(sourceFolder, targetFolder, clipName);
        }
        catch (SortException)
        {
        }
    }

    private static string GetGameFolder(ClipShelfSettings settings, Recording recording) =>
        recording.HasGame ? GameLibrary.GetFolder(settings, recording.Game) : throw new SortException(Texts.ChooseGameFirst);

    private void MoveTo(ClipShelfSettings settings, Recording recording, Guid batch, string gameFolder, IReadOnlyList<string> folders)
    {
        _transfers.EnsureCanMove(recording.FullPath);

        var target = Path.Combine(folders[folders.Count - 1], recording.FileName);
        _transfers.EnsureFree(target);

        var moments = GetMomentMove(settings, recording, gameFolder);
        var createdFolders = folders.Prepend(gameFolder).Where(f => !Directory.Exists(f)).ToArray();
        var clip = new SortedClip(batch, recording.FullPath, target, createdFolders, Moments: moments);
        var needsTransfer = _transfers.IsNeeded(recording.FullPath, target);
        try
        {
            Run(recording.FullPath, () =>
            {
                Directory.CreateDirectory(folders[folders.Count - 1]);
                if (!needsTransfer)
                    File.Move(recording.FullPath, target);

                return target;
            });
        }
        catch
        {
            FolderActivity.DeleteIfEmpty(createdFolders);
            throw;
        }

        if (needsTransfer)
        {
            Queue(clip);
            return;
        }

        Remember(clip);
        if (moments is not null)
            MomentStore.Move(moments.SourceFolder, moments.TargetFolder, recording.FileName);
    }

    private static string Run(string path, Func<string> action, string? problem = null)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException((problem ?? Texts.ClipNotMoved).With(Path.GetFileName(path)), ex);
        }
    }
}
