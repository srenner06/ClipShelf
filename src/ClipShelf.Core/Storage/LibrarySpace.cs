using ClipShelf.Core.Clips;
using ClipShelf.Core.Covers;
using ClipShelf.Core.Files;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Storage;

public sealed record LibrarySpace(IReadOnlyList<GameSpace> Games, string? Drive, long FreeSpace)
{
    public long Total => Games.Sum(g => g.Total);

    public long FootageOfFinishedProjects => Games.Sum(g => g.ArchivableFootage);

    public static LibrarySpace Measure(ClipShelfSettings settings)
    {
        var library = settings.LibraryFolder ?? throw new SortException(Texts.ChooseLibraryFirst);
        var games = new DirectoryInfo(library)
            .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = false })
            .Select(folder => MeasureGame(settings, folder))
            .Append(MeasureClipsWithoutGame(library))
            .Where(g => g.Total > 0)
            .OrderByDescending(g => g.Total)
            .ToArray();

        var drive = FindDrive(library);
        return new LibrarySpace(games, drive?.Name.TrimEnd('\\'), drive?.AvailableFreeSpace ?? 0);
    }

    private static GameSpace MeasureGame(ClipShelfSettings settings, DirectoryInfo folder)
    {
        var projects = ProjectLibrary.GetProjects(settings, folder.Name);
        var openFootage = projects.Where(p => p.Status != ProjectStatus.Done).SelectMany(p => p.Footage).ToHashSet();
        var recordings = SharedFootage.GroupByFile(projects.SelectMany(p => p.Footage)).ToList();
        var sharedFootage = recordings.Where(clips => clips.Count > 1).SelectMany(clips => clips).ToHashSet();
        var footage = recordings.Sum(clips => clips[0].SizeInBytes);
        var countedTwice = projects.Sum(MeasureFootage) - footage;

        return new GameSpace(
            folder.Name,
            CoverStore.Find(folder.FullName),
            projects.Select(p => MeasureProject(p, sharedFootage)).OrderByDescending(p => p.Total).ToArray(),
            InboxScanner.FindClips(folder.FullName, folder.Name, settings.InboxFolderName).Sum(c => c.SizeInBytes),
            footage,
            recordings.Where(clips => !clips.Any(openFootage.Contains)).Sum(clips => clips[0].SizeInBytes),
            MeasureVideos(Path.Combine(folder.FullName, settings.UnusedFolderName)),
            MeasureFiles(folder.FullName, _ => true) - countedTwice);
    }

    private static GameSpace MeasureClipsWithoutGame(string libraryFolder)
    {
        var size = InboxScanner.FindClipsWithoutGame(libraryFolder).Sum(c => c.SizeInBytes);
        return new GameSpace("", null, [], size, 0, 0, 0, size);
    }

    private static ProjectSpace MeasureProject(Project project, HashSet<Recording> sharedFootage)
    {
        var footage = MeasureFootage(project);
        return new ProjectSpace(
            project,
            footage,
            project.Footage.Where(sharedFootage.Contains).Sum(c => c.SizeInBytes),
            MeasureVideos(project.Folder) - footage,
            MeasureFiles(project.Folder, _ => true));
    }

    private static long MeasureFootage(Project project) => project.Footage.Sum(c => c.SizeInBytes);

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
