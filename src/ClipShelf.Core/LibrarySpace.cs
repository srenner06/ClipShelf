namespace ClipShelf.Core;

public sealed record LibrarySpace(IReadOnlyList<GameSpace> Games, string? Drive, long FreeSpace)
{
    public long Total => Games.Sum(g => g.Total);

    public long FootageOfFinishedProjects => Games.SelectMany(g => g.Projects).Where(p => p.Project.Status == ProjectStatus.Done).Sum(p => p.Footage);

    public static LibrarySpace Measure(ClipShelfSettings settings)
    {
        var library = settings.LibraryFolder ?? throw new SortException(Texts.ChooseLibraryFirst);
        var games = new DirectoryInfo(library)
            .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = false })
            .Select(folder => MeasureGame(settings, folder))
            .Where(g => g.Total > 0)
            .OrderByDescending(g => g.Total)
            .ToArray();

        var drive = FindDrive(library);
        return new LibrarySpace(games, drive?.Name.TrimEnd('\\'), drive?.AvailableFreeSpace ?? 0);
    }

    private static GameSpace MeasureGame(ClipShelfSettings settings, DirectoryInfo folder) => new(
        folder.Name,
        CoverStore.Find(folder.FullName),
        ProjectLibrary.GetProjects(settings, folder.Name)
            .Select(project => MeasureProject(settings, project))
            .OrderByDescending(p => p.Total)
            .ToArray(),
        MeasureVideos(Path.Combine(folder.FullName, settings.InboxFolderName)),
        MeasureVideos(Path.Combine(folder.FullName, settings.UnusedFolderName)),
        MeasureFiles(folder.FullName, _ => true));

    private static ProjectSpace MeasureProject(ClipShelfSettings settings, Project project)
    {
        var footage = MeasureVideos(Path.Combine(project.Folder, settings.FootageFolderName));
        return new ProjectSpace(project, footage, MeasureVideos(project.Folder) - footage, MeasureFiles(project.Folder, _ => true));
    }

    private static long MeasureVideos(string folder) => MeasureFiles(folder, MediaFiles.IsVideo);

    private static long MeasureFiles(string folder, Func<FileInfo, bool> isIncluded)
    {
        var directory = new DirectoryInfo(folder);
        if (!directory.Exists)
            return 0;

        return directory
            .EnumerateFiles("*", new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true })
            .Where(isIncluded)
            .Sum(f => f.Length);
    }

    private static DriveInfo? FindDrive(string folder)
    {
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder))!);
            return drive.IsReady ? drive : null;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
