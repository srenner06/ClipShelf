using ClipShelf.Core.Clips;
using ClipShelf.Core.Covers;
using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Projects;

public static class ProjectLibrary
{
    public static IReadOnlyList<Project> GetProjects(ClipShelfSettings settings, string game) =>
        ClipSorter.GetProjectNames(settings, game).Select(name => GetProject(settings, game, name)).ToArray();

    public static IReadOnlyList<Choice> GetChoices(ClipShelfSettings settings, string game) =>
        ClipSorter.GetProjectNames(settings, game)
            .Select(name => new Choice(name, CoverStore.Find(GetFolder(settings, game, name))))
            .ToArray();

    public static Project GetProject(ClipShelfSettings settings, string game, string name)
    {
        var folder = GetFolder(settings, game, name);
        if (!Directory.Exists(folder))
            throw new SortException(Texts.ItemGone.With(name));

        var footageFolder = Path.Combine(folder, settings.FootageFolderName);
        var data = new ProjectData();
        string? error = null;
        try
        {
            data = ProjectStore.Load(folder);
        }
        catch (SortException ex)
        {
            error = ex.Message;
        }

        return new Project(
            game,
            name,
            folder,
            CoverStore.Find(folder),
            data,
            GetVideos(folder, game, data),
            MediaFiles.FindRecordings(footageFolder, game),
            FolderActivity.GetLastUsed(folder, footageFolder),
            error);
    }

    public static void Create(ClipShelfSettings settings, string game, string name)
    {
        EnsureValid(name);

        var folder = GetFolder(settings, game, name.Trim());
        if (Path.Exists(folder))
            throw new SortException(Texts.AlreadyExists.With(name.Trim()));

        Run(Texts.ProjectNotCreated, () => Directory.CreateDirectory(Path.Combine(folder, settings.FootageFolderName)));
    }

    public static void Rename(ClipShelfSettings settings, Project project, string newName)
    {
        EnsureValid(newName);

        if (project.Name == newName.Trim())
            return;

        if (FindNameProblem(settings, project, newName) is { } problem)
            throw new SortException(problem);

        var target = GetFolder(settings, project.Game, newName.Trim());
        Run(Texts.ProjectNotRenamed, () => Directory.Move(project.Folder, target));
        FolderActivity.MarkUsed(target);
    }

    public static string? FindNameProblem(ClipShelfSettings settings, Project project, string newName)
    {
        var target = GetFolder(settings, project.Game, newName.Trim());
        var onlyCaseChanged = string.Equals(project.Folder, target, StringComparison.OrdinalIgnoreCase);
        return !onlyCaseChanged && Path.Exists(target) ? Texts.ProjectNameTaken.With(newName.Trim()) : null;
    }

    public static string GetFolder(ClipShelfSettings settings, string game, string name) =>
        Path.Combine(GameLibrary.GetFolder(settings, game), settings.ProjectsFolderName, name);

    private static ProjectVideo[] GetVideos(string folder, string game, ProjectData data)
    {
        var files = new DirectoryInfo(folder).EnumerateFiles("*", new EnumerationOptions { IgnoreInaccessible = true }).ToList();
        var exports = ToDictionaryByName(files.Where(MediaFiles.IsVideo));
        var images = ToDictionaryByName(files.Where(MediaFiles.IsImage));

        var planned = data.Videos.DistinctBy(v => v.Name, StringComparer.OrdinalIgnoreCase).ToList();
        var others = exports.Keys
            .Except(planned.Select(v => v.Name), StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .Select(name => new VideoData { Name = name });

        return planned
            .Concat(others)
            .Select(video =>
            {
                var export = exports.TryGetValue(video.Name, out var file) ? MediaFiles.ToRecording(file, game) : null;
                var isExporting = export is not null && MediaFiles.IsBeingWritten(export);
                return new ProjectVideo(
                    video,
                    isExporting ? null : export,
                    images.TryGetValue(video.Name, out var image) ? new ImageFile(image.FullName, image.LastWriteTimeUtc) : null,
                    isExporting);
            })
            .ToArray();
    }

    private static Dictionary<string, FileInfo> ToDictionaryByName(IEnumerable<FileInfo> files) =>
        files
            .GroupBy(f => Path.GetFileNameWithoutExtension(f.Name), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.MaxBy(f => f.LastWriteTimeUtc)!, StringComparer.OrdinalIgnoreCase);

    private static void EnsureValid(string name)
    {
        if (ItemName.GetError(name) is { } error)
            throw new SortException(error);
    }

    private static void Run(string problem, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(problem, ex);
        }
    }
}
