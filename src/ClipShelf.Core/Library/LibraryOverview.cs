using ClipShelf.Core.Clips;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Library;

public sealed record LibraryOverview(IReadOnlyList<Game> Games, IReadOnlyList<Project> Projects, int ClipsWithoutGame)
{
    public IReadOnlyList<GameClips> ClipsToSort => Games
        .Where(g => g.UnsortedClips > 0)
        .OrderByDescending(g => g.LastUsed)
        .Select(g => new GameClips(g.Name, g.Cover, g.UnsortedClips))
        .Prepend(new GameClips("", null, ClipsWithoutGame))
        .Where(c => c.Count > 0)
        .ToArray();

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
        var games = GameLibrary.Scan(settings);
        return new LibraryOverview(
            games,
            games.SelectMany(g => ProjectLibrary.GetProjects(settings, g.Name)).ToArray(),
            InboxScanner.FindClipsWithoutGame(settings.LibraryFolder!).Count);
    }
}
