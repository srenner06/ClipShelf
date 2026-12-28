using ClipShelf.Core.Clips;
using ClipShelf.Core.Covers;
using ClipShelf.Core.Files;
using ClipShelf.Core.YouTube;

namespace ClipShelf.Core.Projects;

public static class ProjectEditor
{
    public static void SetState(Project project, ProjectState state) =>
        ProjectStore.Update(project.Folder, data => data with { State = state });

    public static void SetNotes(Project project, string notes) =>
        ProjectStore.Update(project.Folder, data => data with { Notes = notes });

    public static void SetTags(Project project, IEnumerable<string> tags)
    {
        var cleaned = tags.Select(t => t.Trim()).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        ProjectStore.Update(project.Folder, data => data with { Tags = cleaned });
    }

    public static void AddVideo(Project project, string name)
    {
        var trimmed = GetValidName(name);
        if (FindNameProblem(project, trimmed) is { } problem)
            throw new SortException(problem);

        ProjectStore.Update(project.Folder, data => WithVideo(data, trimmed, new VideoData { Name = trimmed }));
    }

    public static void SetYouTubeLink(Project project, ProjectVideo video, string youTubeUrl)
    {
        var link = YouTubeLink.Parse(youTubeUrl);
        if (link is null && !string.IsNullOrWhiteSpace(youTubeUrl))
            throw new SortException(Texts.NotAYouTubeLink);

        ProjectStore.Update(project.Folder, data => WithVideo(data, video.Name, video.Data with
        {
            YouTubeUrl = link?.AbsoluteUri ?? "",
            YouTube = link == video.YouTubeUri ? video.Data.YouTube : null,
            UploadToYouTube = video.Data.UploadToYouTube || video.YouTubeUri is not null || link is not null,
        }));
    }

    public static void SetYouTubeDetails(Project project, ProjectVideo video, YouTubeDetails details) =>
        ProjectStore.Update(project.Folder, data => WithVideo(data, video.Name, video.Data with
        {
            YouTube = new YouTubeSnapshot
            {
                Title = details.Title,
                Description = details.Description ?? video.Data.YouTube?.Description ?? "",
                FetchedAt = DateTime.Now,
            },
        }));

    public static void SetUploadToYouTube(Project project, ProjectVideo video, bool uploadToYouTube) =>
        ProjectStore.Update(project.Folder, data => WithVideo(data, video.Name, video.Data with { UploadToYouTube = uploadToYouTube }));

    public static void RemoveVideo(Project project, ProjectVideo video)
    {
        if (video.File is not null)
            throw new SortException(Texts.VideoHasFile.With(video.Name));

        RemoveData(project, video);
    }

    internal static void RemoveData(Project project, ProjectVideo video) =>
        ProjectStore.Update(project.Folder, data => data with { Videos = GetVideosExcept(data, video.Name) });

    public static void RenameVideo(Project project, ProjectVideo video, string newName)
    {
        var name = GetValidName(newName);
        if (FindNameProblem(project, name, video) is { } problem)
            throw new SortException(problem);

        var existing = FindOther(project, name, video);
        ProjectStore.Load(project.Folder);
        var renamed = RenameFiles(project.Folder, video.Name, name);
        try
        {
            var details = existing is not null && IsEmpty(video.Data) ? existing.Data : video.Data;
            ProjectStore.Update(project.Folder, data => WithVideo(
                existing is null ? data : data with { Videos = GetVideosExcept(data, name) },
                video.Name,
                details with { Name = name }));
        }
        catch
        {
            UndoRenames(renamed);
            throw;
        }
    }

    public static string? FindNameProblem(Project project, string newName, ProjectVideo? video = null)
    {
        var name = newName.Trim();
        if (name.Equals(CoverStore.FileName, StringComparison.OrdinalIgnoreCase))
            return Texts.NameIsPicture;

        if (FindOther(project, name, video) is { } existing && (video is null || !CanMerge(video, existing)))
            return Texts.VideoNameTaken.With(name);

        if (video is null || string.Equals(video.Name, name, StringComparison.OrdinalIgnoreCase))
            return null;

        var takenFile = GetFiles(project.Folder, video.Name).Select(f => name + f.Extension).FirstOrDefault(f => File.Exists(Path.Combine(project.Folder, f)));
        return takenFile is null ? null : Texts.VideoFileTaken.With(takenFile);
    }

    private static bool CanMerge(ProjectVideo video, ProjectVideo existing) =>
        (video.File is null) != (existing.File is null) && (IsEmpty(video.Data) || IsEmpty(existing.Data));

    private static bool IsEmpty(VideoData data) =>
        !data.UploadToYouTube && data.YouTubeUrl.Length == 0;

    private static ProjectVideo? FindOther(Project project, string name, ProjectVideo? video) =>
        project.Videos.FirstOrDefault(v => v.Name != video?.Name && string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase));

    private static string GetValidName(string name)
    {
        if (ItemName.GetError(name) is { } error)
            throw new SortException(error);

        return name.Trim();
    }

    private static ProjectData WithVideo(ProjectData data, string currentName, VideoData video)
    {
        var videos = data.Videos.ToList();
        var index = videos.FindIndex(v => string.Equals(v.Name, currentName, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
            videos.Add(video);
        else
            videos[index] = video;

        return data with { Videos = videos };
    }

    private static VideoData[] GetVideosExcept(ProjectData data, string name) =>
        data.Videos.Where(v => !string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase)).ToArray();

    private static List<(string From, string To)> RenameFiles(string folder, string oldName, string newName)
    {
        var renamed = new List<(string From, string To)>();
        if (oldName == newName)
            return renamed;

        try
        {
            foreach (var file in GetFiles(folder, oldName))
            {
                var target = Path.Combine(folder, newName + file.Extension);
                File.Move(file.FullName, target);
                renamed.Add((file.FullName, target));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            UndoRenames(renamed);
            throw FileError.ToSortException(Texts.VideoNotRenamed, ex);
        }

        return renamed;
    }

    internal static FileInfo[] GetFiles(string folder, string videoName) =>
        new DirectoryInfo(folder)
            .GetFiles()
            .Where(f => MediaFiles.IsVideo(f) || MediaFiles.IsImage(f))
            .Where(f => string.Equals(Path.GetFileNameWithoutExtension(f.Name), videoName, StringComparison.OrdinalIgnoreCase))
            .ToArray();

    private static void UndoRenames(List<(string From, string To)> renamed)
    {
        foreach (var (from, to) in renamed)
            File.Move(to, from);
    }
}
