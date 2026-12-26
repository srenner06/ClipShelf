namespace ClipShelf.Core;

public static class ProjectStore
{
    public const string FileName = "project.json";

    private static readonly Lock UpdateLock = new();

    public static ProjectData Load(string projectFolder)
    {
        var file = Path.Combine(projectFolder, FileName);
        var data = JsonFile.Load<ProjectData>(file) ?? new ProjectData();
        if (data.Tags.Contains(null!) || data.Videos.Contains(null!))
            throw JsonFile.Damaged(file);

        return data.Version > ProjectData.CurrentVersion ? throw JsonFile.Newer(file) : data;
    }

    public static void Update(string projectFolder, Func<ProjectData, ProjectData> change)
    {
        lock (UpdateLock)
            JsonFile.Save(Path.Combine(projectFolder, FileName), change(Load(projectFolder)), "The project could not be saved");
    }
}
