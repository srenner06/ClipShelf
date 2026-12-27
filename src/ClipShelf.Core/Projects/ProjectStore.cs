using ClipShelf.Core.Files;

namespace ClipShelf.Core.Projects;

public static class ProjectStore
{
    public const string FileName = "project.json";

    private static readonly Lock UpdateLock = new();

    public static ProjectData Load(string projectFolder)
    {
        var path = Path.Combine(projectFolder, FileName);
        var data = JsonFile.Load<ProjectData>(path) ?? new ProjectData();
        if (data.Tags.Contains(null!) || data.ArchivedFootage.Contains(null!) || data.Videos.Contains(null!))
            throw JsonFile.Damaged(path);

        return data.Version > ProjectData.CurrentVersion ? throw JsonFile.Newer(path) : data;
    }

    public static void Update(string projectFolder, Func<ProjectData, ProjectData> change)
    {
        lock (UpdateLock)
            JsonFile.Save(Path.Combine(projectFolder, FileName), change(Load(projectFolder)), Texts.ProjectNotSaved);
    }
}
