using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Clips;

public sealed class FootageArchive
{
    private readonly TransferQueue _transfers;

    public FootageArchive(TransferQueue transfers)
    {
        _transfers = transfers;
    }

    public static IReadOnlyList<ArchivedClip> GetClips(Project project) =>
        project.ArchivedFootage.Select(path => new ArchivedClip(path, GetSize(path))).ToArray();

    public static void Link(ClipShelfSettings settings, Project project, IReadOnlyList<string> paths)
    {
        var knownNames = project.Footage.Select(c => c.FileName).Concat(project.ArchivedFootage.Select(p => Path.GetFileName(p)))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths)
        {
            var fileName = Path.GetFileName(path);
            if (!MediaFiles.IsVideo(new FileInfo(path)))
                throw new SortException(Texts.NotAVideo.With(fileName));

            if (SettingsValidator.IsInLibrary(settings, path))
                throw new SortException(Texts.InLibrary.With(fileName));

            if (!knownNames.Add(fileName))
                throw new SortException(Texts.AlreadyInProject.With(fileName));
        }

        Remember(project, paths);
    }

    public static void Unlink(Project project, ArchivedClip clip) => Forget(project, clip.FullPath);

    public bool IsBusy(Project project) => _transfers.Active.Any(t => IsPartOf(t, project));

    public static bool IsPartOf(Transfer transfer, Project project) =>
        SettingsValidator.IsSameOrInside(transfer.SourcePath, project.Folder) || SettingsValidator.IsSameOrInside(transfer.TargetPath, project.Folder);

    public void Archive(ClipShelfSettings settings, Project project)
    {
        if (settings.ArchiveFolder is not { } archiveFolder)
            throw new SortException(Texts.ChooseArchiveFirst);

        if (SettingsValidator.IsInLibrary(settings, archiveFolder))
            throw new SortException(Texts.ArchiveInLibrary);

        TransferQueue.EnsureFolderIsThere(archiveFolder);

        var moves = project.Footage.Select(c => (SourcePath: c.FullPath, TargetPath: Path.Combine(archiveFolder, project.Game, c.FileName))).ToArray();
        if (moves.DistinctBy(m => m.TargetPath, StringComparer.OrdinalIgnoreCase).Count() < moves.Length)
            throw new SortException(Texts.SameNameTwice);

        foreach (var (sourcePath, targetPath) in moves)
        {
            _transfers.EnsureCanMove(sourcePath);
            if (!IsProbablySameRecording(sourcePath, targetPath))
                _transfers.EnsureFree(targetPath);
        }

        Remember(project, moves.Select(m => m.TargetPath));
        foreach (var (sourcePath, targetPath) in moves)
        {
            _transfers.Add(new Transfer(sourcePath, targetPath, isUndo: false, t =>
            {
                if (t.State != TransferState.Completed)
                    TryForget(project, targetPath);
            })
            {
                IdenticalPath = targetPath,
            });
        }
    }

    public static bool IsUsedElsewhere(ClipShelfSettings settings, Project project, ArchivedClip clip) =>
        LibraryOverview.Load(settings).Projects
            .Where(p => !string.Equals(p.Folder, project.Folder, StringComparison.OrdinalIgnoreCase))
            .Any(p => p.Error is not null || p.Data.ArchivedFootage.Contains(clip.FullPath, StringComparer.OrdinalIgnoreCase));

    public void BringBack(ClipShelfSettings settings, Project project, ArchivedClip clip)
    {
        var targetPath = Path.Combine(project.Folder, settings.FootageFolderName, clip.FileName);
        _transfers.EnsureCanMove(clip.FullPath);
        _transfers.EnsureFree(targetPath);

        _transfers.Add(new Transfer(clip.FullPath, targetPath, isUndo: true, t =>
        {
            if (t.State == TransferState.Completed)
                TryForget(project, clip.FullPath);
        })
        {
            IdenticalPath = FindInOtherProjects(settings, project, clip),
            KeepsSource = IsUsedElsewhere(settings, project, clip),
        });
    }

    internal static HashSet<string> FindArchivedPaths(ClipShelfSettings settings)
    {
        var projects = GameLibrary.GetNames(settings).SelectMany(game => ProjectLibrary.GetProjects(settings, game)).ToList();
        if (projects.FirstOrDefault(p => p.Error is not null) is { } damagedProject)
            throw new SortException(Texts.ArchiveUseUnknown.With(damagedProject.Name, damagedProject.Game));

        return projects.SelectMany(p => p.ArchivedFootage).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private bool IsProbablySameRecording(string sourcePath, string targetPath)
    {
        var transfers = _transfers.Active.Where(t => IsSamePath(t.SourcePath, targetPath) || IsSamePath(t.TargetPath, targetPath)).ToList();
        return transfers.Count > 0
            ? transfers.All(t => IsSamePath(t.TargetPath, targetPath) && HardLink.IsSameFile(t.SourcePath, sourcePath))
            : GetSize(targetPath) is { } size && size == GetSize(sourcePath);
    }

    private static bool IsSamePath(string firstPath, string secondPath) => string.Equals(firstPath, secondPath, StringComparison.OrdinalIgnoreCase);

    private static string? FindInOtherProjects(ClipShelfSettings settings, Project project, ArchivedClip clip) =>
        SharedFootage.GetOtherProjects(settings, project)
            .SelectMany(p => p.Footage)
            .FirstOrDefault(c => c.SizeInBytes == clip.SizeInBytes && string.Equals(c.FileName, clip.FileName, StringComparison.OrdinalIgnoreCase))
            ?.FullPath;

    private static long? GetSize(string path)
    {
        try
        {
            var file = new FileInfo(path);
            return file.Exists ? file.Length : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static void Remember(Project project, IEnumerable<string> paths) =>
        ProjectStore.Update(project.Folder, data => data with
        {
            ArchivedFootage = data.ArchivedFootage.Union(paths, StringComparer.OrdinalIgnoreCase).ToArray(),
        });

    private static void Forget(Project project, string path) =>
        ProjectStore.Update(project.Folder, data => data with
        {
            ArchivedFootage = data.ArchivedFootage.Where(p => !string.Equals(p, path, StringComparison.OrdinalIgnoreCase)).ToArray(),
        });

    private static void TryForget(Project project, string path)
    {
        try
        {
            Forget(project, path);
        }
        catch (SortException)
        {
        }
    }
}
