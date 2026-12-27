using ClipShelf.Core.Clips;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Library;

public sealed record LibraryOverview(IReadOnlyList<Game> Games, IReadOnlyList<Project> Projects, IReadOnlyList<GameClips> ClipsToSort)
{
    public IReadOnlyList<Project> ProjectsToEdit => Projects
        .Where(p => p.Status is ProjectStatus.ToDo or ProjectStatus.Editing)
        .OrderByDescending(p => p.Status == ProjectStatus.Editing)
        .ThenByDescending(p => p.LastUsed)
        .ToArray();

    public IReadOnlyList<VideoToUpload> VideosToUpload => Projects
        .Where(p => p.Status != ProjectStatus.OnHold)
        .SelectMany(p => p.Videos.Where(v => v.Status == VideoStatus.ToUpload).Select(v => new VideoToUpload(p, v)))
        .OrderByDescending(v => v.Video.File!.RecordedAt)
        .ToArray();

    public IReadOnlyList<Project> RecentProjects => Projects.OrderByDescending(p => p.LastUsed).ToArray();

    public IReadOnlyList<Project> DamagedProjects => Projects.Where(p => p.Error is not null).ToArray();

    public static LibraryOverview Load(ClipShelfSettings settings)
    {
        var clips = InboxScanner.Scan(settings);
        var games = GameLibrary.Scan(settings, clips);
        return new LibraryOverview(
            games,
            games.SelectMany(g => ProjectLibrary.GetProjects(settings, g.Name)).ToArray(),
            GetClipsToSort(clips, games));
    }

    private static GameClips[] GetClipsToSort(IReadOnlyList<Recording> clips, IReadOnlyList<Game> games)
    {
        var gamesByName = games.ToDictionary(g => g.Name);
        return clips
            .GroupBy(c => c.Game)
            .Select(group => (Name: group.Key, Game: gamesByName.GetValueOrDefault(group.Key), Clips: group.ToArray()))
            .OrderBy(g => g.Name.Length > 0)
            .ThenByDescending(g => g.Game?.LastUsed ?? g.Clips.Max(c => c.RecordedAt).ToUniversalTime())
            .Select(g => new GameClips(g.Name, g.Game?.Cover, g.Clips.Length))
            .ToArray();
    }
}
