namespace ClipShelf.Core;

public sealed class FootageArchive
{
    private readonly TransferQueue _transfers;

    public FootageArchive(TransferQueue transfers)
    {
        _transfers = transfers;
    }

    public static string? GetFolder(ClipShelfSettings settings) =>
        settings.ArchiveFolder ?? (settings.UnusedClips == UnusedClips.OtherFolder ? settings.OtherUnusedFolder : null);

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
                throw new SortException($"{fileName} isn't a video.");

            if (SettingsValidator.IsInLibrary(settings, path))
                throw new SortException($"{fileName} is in your recordings folder. Only recordings stored somewhere else can be linked.");

            if (!knownNames.Add(fileName))
                throw new SortException($"This project already has a recording named {fileName}.");
        }

        Remember(project, paths);
    }

    public static void Unlink(Project project, ArchivedClip clip) => Forget(project, clip.FullPath);

    public bool IsBusy(Project project) => _transfers.Active.Any(t => IsPartOf(t, project));

    public static bool IsPartOf(Transfer transfer, Project project) =>
        SettingsValidator.IsSameOrInside(transfer.SourcePath, project.Folder) || SettingsValidator.IsSameOrInside(transfer.TargetPath, project.Folder);

    public void Archive(ClipShelfSettings settings, Project project)
    {
        if (GetFolder(settings) is not { } archiveFolder)
            throw new SortException("Choose an archive folder in the settings first.");

        if (SettingsValidator.IsInLibrary(settings, archiveFolder))
            throw new SortException("The archive folder is inside your recordings folder. Choose another one in the settings.");

        TransferQueue.EnsureFolderIsThere(archiveFolder);

        var moves = project.Footage.Select(c => (SourcePath: c.FullPath, TargetPath: Path.Combine(archiveFolder, project.Game, c.FileName))).ToArray();
        if (moves.DistinctBy(m => m.TargetPath, StringComparer.OrdinalIgnoreCase).Count() < moves.Length)
            throw new SortException("Two clips of this project have the same name. Rename one of them first.");

        foreach (var (sourcePath, targetPath) in moves)
        {
            _transfers.EnsureCanMove(sourcePath);
            _transfers.EnsureFree(targetPath);
        }

        Remember(project, moves.Select(m => m.TargetPath));
        foreach (var (sourcePath, targetPath) in moves)
        {
            _transfers.Add(new Transfer(sourcePath, targetPath, isUndo: false, t =>
            {
                if (t.State != TransferState.Completed)
                    TryForget(project, targetPath);
            }));
        }
    }

    public void BringBack(ClipShelfSettings settings, Project project, ArchivedClip clip)
    {
        var targetPath = Path.Combine(project.Folder, settings.FootageFolderName, clip.FileName);
        _transfers.EnsureCanMove(clip.FullPath);
        _transfers.EnsureFree(targetPath);

        _transfers.Add(new Transfer(clip.FullPath, targetPath, isUndo: true, t =>
        {
            if (t.State == TransferState.Completed)
                TryForget(project, clip.FullPath);
        }));
    }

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
