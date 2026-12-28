using ClipShelf.Core.Files;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Clips;

public sealed class ClipImporter
{
    private readonly ClipSorter _sorter;
    private readonly TransferQueue _transfers;

    public ClipImporter(ClipSorter sorter, TransferQueue transfers)
    {
        _sorter = sorter;
        _transfers = transfers;
    }

    public static IReadOnlyList<Recording> FindVideos(IReadOnlyList<string> paths)
    {
        try
        {
            var videos = paths
                .SelectMany(p => Directory.Exists(p) ? MediaFiles.FindRecordings(p, "") : FindVideo(p))
                .DistinctBy(v => v.FullPath, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            return videos.Length > 0 ? videos : throw new SortException(Texts.NoVideosDropped);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(Texts.FilesNotAdded, ex);
        }
    }

    public ImportPlan PlanInbox(ClipShelfSettings settings, IReadOnlyList<Recording> videos)
    {
        var library = settings.LibraryFolder ?? throw new SortException(Texts.ChooseLibraryFirst);
        var inboxPaths = InboxScanner.Scan(settings).Select(c => c.FullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return Plan(settings, videos, library, v => v.FileName, video =>
        {
            if (inboxPaths.Contains(video.FullPath) || SettingsValidator.IsInLibrary(settings, video.FullPath))
                return Texts.AlreadyInClipShelf.With(video.FileName);

            return File.Exists(Path.Combine(library, video.FileName)) ? Texts.ExistsInInbox.With(video.FileName) : null;
        });
    }

    public ImportPlan PlanFootage(ClipShelfSettings settings, Project project, IReadOnlyList<Recording> videos)
    {
        var footageFolder = Path.Combine(project.Folder, settings.FootageFolderName);
        var archivedNames = project.ArchivedFootage.Select(p => Path.GetFileName(p)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return Plan(settings, videos, footageFolder, v => v.FileName, video =>
            archivedNames.Contains(video.FileName) || File.Exists(Path.Combine(footageFolder, video.FileName)) ? Texts.ExistsInProject.With(video.FileName) : null);
    }

    public ImportPlan PlanExports(ClipShelfSettings settings, Project project, IReadOnlyList<Recording> videos)
    {
        var takenNames = project.Videos.Where(v => v.File is not null).Select(v => v.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return Plan(settings, videos, project.Folder, GetVideoName, video =>
            takenNames.Contains(GetVideoName(video)) ? Texts.VideoNameTaken.With(GetVideoName(video)) : null);
    }

    public void AddToInbox(ClipShelfSettings settings, IReadOnlyList<Recording> videos, bool keepsOriginals)
    {
        EnsureCanAdd(PlanInbox(settings, videos), keepsOriginals);
        if (keepsOriginals)
            _sorter.Add(videos, settings.LibraryFolder!, keepsOriginals);
        else
            _sorter.MoveToInbox(settings, videos);
    }

    public void AddFootage(ClipShelfSettings settings, Project project, IReadOnlyList<Recording> videos, bool keepsOriginals)
    {
        EnsureCanAdd(PlanFootage(settings, project, videos), keepsOriginals);
        if (keepsOriginals)
            _sorter.Add(videos, Path.Combine(project.Folder, settings.FootageFolderName), keepsOriginals);
        else
            _sorter.MoveToProject(settings, videos.Select(v => v with { Game = project.Game }).ToArray(), project.Name);
    }

    public void AddExports(ClipShelfSettings settings, Project project, IReadOnlyList<Recording> videos, bool keepsOriginals)
    {
        EnsureCanAdd(PlanExports(settings, project, videos), keepsOriginals);
        _sorter.Add(videos, project.Folder, keepsOriginals);
    }

    private static IEnumerable<Recording> FindVideo(string path)
    {
        var file = new FileInfo(path);
        return file.Exists && MediaFiles.IsVideo(file) ? [MediaFiles.ToRecording(file, "")] : [];
    }

    private static string GetVideoName(Recording video) => Path.GetFileNameWithoutExtension(video.FileName);

    private static void EnsureCanAdd(ImportPlan plan, bool keepsOriginals)
    {
        if (plan.Problems.FirstOrDefault() is { } problem)
            throw new SortException(problem);

        if (!keepsOriginals && plan.MoveProblem is not null)
            throw new SortException(plan.MoveProblem);
    }

    private ImportPlan Plan(ClipShelfSettings settings, IReadOnlyList<Recording> videos, string targetFolder, Func<Recording, string> getName, Func<Recording, string?> findProblem)
    {
        var addableVideos = new List<Recording>();
        var problems = new List<string>();
        foreach (var sameNames in videos.GroupBy(getName, StringComparer.OrdinalIgnoreCase))
        {
            var video = sameNames.First();
            var problem = sameNames.Count() > 1
                ? Texts.DroppedSameName.With(sameNames.Key)
                : findProblem(video) ?? FindTransferProblem(video, targetFolder);
            if (problem is null)
                addableVideos.Add(video);
            else
                problems.Add(problem);
        }

        if (addableVideos.Count == 0)
            throw new SortException(problems.Count == 1 ? problems.Single() : Texts.NothingAddable.With(problems.First()));

        return new ImportPlan(addableVideos, problems, KnownClipFinder.DescribeKnown(settings, addableVideos), FindMoveProblem(settings, addableVideos));
    }

    private string? FindTransferProblem(Recording video, string targetFolder)
    {
        try
        {
            _transfers.EnsureCanMove(video.FullPath);
            _transfers.EnsureFree(Path.Combine(targetFolder, video.FileName));
            return null;
        }
        catch (SortException ex)
        {
            return ex.Message;
        }
    }

    private static string? FindMoveProblem(ClipShelfSettings settings, IReadOnlyList<Recording> videos)
    {
        try
        {
            var archivedPaths = FootageArchive.FindArchivedPaths(settings);
            return videos.FirstOrDefault(v => archivedPaths.Contains(v.FullPath)) is { } video ? Texts.ArchivedNotMoved.With(video.FileName) : null;
        }
        catch (SortException ex)
        {
            return ex.Message;
        }
    }
}
