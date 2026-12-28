using ClipShelf.Core.Files;
using ClipShelf.Core.Moments;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Clips;

public sealed class RecordingRenamer
{
    private readonly TransferQueue _transfers;
    private readonly ClipSorter _sorter;

    public RecordingRenamer(TransferQueue transfers, ClipSorter sorter)
    {
        _transfers = transfers;
        _sorter = sorter;
    }

    public string Rename(ClipShelfSettings settings, Recording recording, string newName)
    {
        if (ItemName.GetError(newName) is { } error)
            throw new SortException(error);

        var newPath = GetNewPath(recording, newName);
        var newFileName = Path.GetFileName(newPath);
        if (newPath == recording.FullPath)
            return newPath;

        _transfers.EnsureCanMove(recording.FullPath);
        try
        {
            var otherNames = FindOtherNames(settings, recording);
            if (IsTaken(recording, newPath, otherNames))
                throw new SortException(Texts.RecordingNameTaken.With(newFileName));

            var momentsFolder = ClipOrigin.GetMomentsFolder(settings, recording.FullPath);
            MomentStore.Load(momentsFolder, recording.FileName);

            File.Move(recording.FullPath, newPath);
            try
            {
                MomentStore.Rename(momentsFolder, recording.FileName, newFileName, keepsOldName: otherNames.Contains(recording.FileName));
            }
            catch
            {
                File.Move(newPath, recording.FullPath);
                throw;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(Texts.RecordingNotRenamed, ex);
        }

        _sorter.ChangePath(recording.FullPath, newPath);
        return newPath;
    }

    public string? FindNameProblem(ClipShelfSettings settings, Recording recording, string newName)
    {
        var newPath = GetNewPath(recording, newName);
        return IsTaken(recording, newPath, FindOtherNames(settings, recording)) ? Texts.RecordingNameTaken.With(Path.GetFileName(newPath)) : null;
    }

    private bool IsTaken(Recording recording, string newPath, HashSet<string> otherNames) =>
        !IsSameName(newPath, recording.FullPath)
        && (File.Exists(newPath) || _transfers.Contains(newPath) || otherNames.Contains(Path.GetFileName(newPath)));

    private static string GetNewPath(Recording recording, string newName) =>
        Path.Combine(Path.GetDirectoryName(recording.FullPath)!, newName.Trim() + Path.GetExtension(recording.FullPath));

    private static HashSet<string> FindOtherNames(ClipShelfSettings settings, Recording recording)
    {
        var momentsFolder = ClipOrigin.GetMomentsFolder(settings, recording.FullPath);
        var inboxClips = InboxScanner.Scan(settings)
            .Select(c => c.FullPath)
            .Where(p => IsSameName(ClipOrigin.GetMomentsFolder(settings, p), momentsFolder));
        var projectClips = recording.HasGame
            ? ProjectLibrary.GetProjects(settings, recording.Game).SelectMany(p => p.Footage.Select(c => c.FullPath).Concat(p.ArchivedFootage))
            : [];

        return inboxClips
            .Concat(projectClips)
            .Where(p => !IsSameName(p, recording.FullPath))
            .Select(p => Path.GetFileName(p))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsSameName(string first, string second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}
