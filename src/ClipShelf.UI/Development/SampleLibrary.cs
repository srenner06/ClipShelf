using System.Globalization;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;

namespace ClipShelf.UI.Development;

internal static class SampleLibrary
{
    private const string LongName = "A Game With Such a Long Name That It Does Not Fit Into Most Places";
    private const string YouTubeUrl = "https://www.youtube.com/watch?v=aqz-KE-bpKQ";

    public static void Create(ClipShelfSettings settings)
    {
        var library = settings.LibraryFolder!;
        CreateVideo(library, $"Hollow Knight {GetClipName(1)}");
        CreateVideo(library, GetClipName(2));

        foreach (var hours in new[] { 3, 4, 28 })
            CreateVideo(Path.Combine(library, "Hollow Knight", settings.InboxFolderName), GetClipName(hours));

        CreateVideo(Path.Combine(library, "Cuphead", settings.InboxFolderName), GetClipName(50));
        CreateVideo(Path.Combine(library, LongName, settings.InboxFolderName), GetClipName(75));

        CreateProject(settings, "Hollow Knight", "Mantis Lords", new ProjectData());
        CreateProject(settings, "Hollow Knight", "Gameplay", new ProjectData { State = ProjectState.Editing, Tags = ["Boss", "No hit"], Notes = "Cut the first two attempts." });
        CreateProject(settings, "Hollow Knight", "Radiance", new ProjectData { Videos = [new VideoData { Name = "Radiance", YouTubeUrl = YouTubeUrl }] }, "Radiance", "Highlights");
        CreateProject(settings, "Celeste", "Summit", new ProjectData { Videos = [new VideoData { Name = "Summit", UploadToYouTube = true }] }, "Summit");
        CreateProject(settings, "Celeste", "Farewell", new ProjectData { State = ProjectState.OnHold });
        CreateProject(settings, LongName, "A Project With a Long Name That Has to Be Shortened Somewhere", new ProjectData());

        var damagedProject = CreateProject(settings, "Cuphead", "Damaged project", new ProjectData());
        File.WriteAllText(Path.Combine(damagedProject, ProjectStore.FileName), "{ damaged");
    }

    private static string CreateProject(ClipShelfSettings settings, string game, string name, ProjectData data, params string[] exportedVideos)
    {
        var folder = ProjectLibrary.GetFolder(settings, game, name);
        CreateVideo(Path.Combine(folder, settings.FootageFolderName), GetClipName(100 + name.Length));
        ProjectStore.Update(folder, _ => data);
        foreach (var video in exportedVideos)
            CreateVideo(folder, video);

        return folder;
    }

    private static void CreateVideo(string folder, string name)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"{name}.mp4");
        File.WriteAllText(path, "This is not a real video.");
        File.SetLastWriteTime(path, DateTime.Now.AddHours(-1));
    }

    private static string GetClipName(int hoursAgo) =>
        DateTime.Now.AddHours(-hoursAgo).ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture);
}
