using ClipShelf.Core.Clips;
using ClipShelf.Core.Covers;
using ClipShelf.Core.Files;

namespace ClipShelf.Core.Projects;

public sealed record ProjectContents(int OtherFiles, long SizeInBytes)
{
    public static ProjectContents Measure(Project project)
    {
        try
        {
            var files = new DirectoryInfo(project.Folder)
                .EnumerateFiles("*", new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true })
                .ToList();
            var known = project.Footage.Select(c => c.FullPath)
                .Concat(project.Videos.SelectMany(v => ProjectEditor.GetFiles(project.Folder, v.Name)).Select(f => f.FullName))
                .Append(Path.Combine(project.Folder, ProjectStore.FileName))
                .Append(CoverStore.Find(project.Folder)?.FullPath ?? "")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            return new ProjectContents(files.Count(f => !known.Contains(f.FullName)), files.Sum(f => f.Length));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(Texts.ProjectNotDeleted, ex);
        }
    }
}
