using ClipShelf.Core.Files;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Clips;

public sealed class SharedFootage
{
    private readonly TransferQueue _transfers;

    public SharedFootage(TransferQueue transfers)
    {
        _transfers = transfers;
    }

    public void Share(ClipShelfSettings settings, Recording recording, string projectName)
    {
        if (ItemName.GetError(projectName) is { } error)
            throw new SortException(error);

        _transfers.EnsureCanMove(recording.FullPath);

        var projectFolder = ProjectLibrary.GetFolder(settings, recording.Game, projectName.Trim());
        var footageFolder = Path.Combine(projectFolder, settings.FootageFolderName);
        var targetPath = Path.Combine(footageFolder, recording.FileName);
        if (File.Exists(targetPath) || _transfers.Contains(targetPath) || IsArchivedIn(projectFolder, recording.FileName))
            throw new SortException(Texts.ExistsInProject.With(recording.FileName));

        var createdFolders = new[] { projectFolder, footageFolder }.Where(f => !Directory.Exists(f)).ToArray();
        try
        {
            Directory.CreateDirectory(footageFolder);
            HardLink.Create(targetPath, recording.FullPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            FolderActivity.DeleteIfEmpty(createdFolders);
            throw FileError.ToSortException(Texts.RecordingNotAdded, ex);
        }
    }

    public void Remove(ClipShelfSettings settings, Project project, Recording recording)
    {
        _transfers.EnsureCanMove(recording.FullPath);
        if (!FindOtherProjects(settings, project).ContainsKey(recording.FullPath))
            throw new SortException(Texts.NotUsedElsewhere.With(recording.FileName));

        try
        {
            File.Delete(recording.FullPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(Texts.RecordingNotRemoved, ex);
        }
    }

    public static IReadOnlyDictionary<string, IReadOnlyList<string>> FindOtherProjects(ClipShelfSettings settings, Project project)
    {
        var otherProjects = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        var sharedClips = project.Footage.Where(c => HardLink.FindSharedId(c.FullPath) is not null).ToList();
        if (sharedClips.Count == 0)
            return otherProjects;

        var others = GetOtherProjects(settings, project);
        foreach (var clip in sharedClips)
        {
            var names = others.Where(p => p.Footage.Any(c => c.SizeInBytes == clip.SizeInBytes && HardLink.IsSameFile(c.FullPath, clip.FullPath))).Select(p => p.Name).Order(StringComparer.CurrentCultureIgnoreCase).ToArray();
            if (names.Length > 0)
                otherProjects[clip.FullPath] = names;
        }

        return otherProjects;
    }

    internal static IEnumerable<IReadOnlyList<Recording>> GroupByFile(IEnumerable<Recording> clips) =>
        clips
            .GroupBy(c => c.SizeInBytes)
            .SelectMany(sameSize => sameSize.Count() == 1
                ? [sameSize.ToArray()]
                : sameSize.GroupBy(c => HardLink.FindSharedId(c.FullPath) is { } id ? (object)id : c.FullPath).Select(g => g.ToArray()));

    internal static IReadOnlyList<Project> GetOtherProjects(ClipShelfSettings settings, Project project) =>
        ProjectLibrary.GetProjects(settings, project.Game).Where(p => !string.Equals(p.Folder, project.Folder, StringComparison.OrdinalIgnoreCase)).ToArray();

    private static bool IsArchivedIn(string projectFolder, string fileName) =>
        Directory.Exists(projectFolder)
        && ProjectStore.Load(projectFolder).ArchivedFootage.Any(p => string.Equals(Path.GetFileName(p), fileName, StringComparison.OrdinalIgnoreCase));
}
