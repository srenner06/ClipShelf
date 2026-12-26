namespace ClipShelf.Core;

public sealed record LibraryOverview(IReadOnlyList<Game> Games, IReadOnlyList<Project> Projects)
{
    public IReadOnlyList<Game> GamesToSort => Games.Where(g => g.UnsortedClips > 0).OrderByDescending(g => g.LastUsed).ToArray();

    public IReadOnlyList<Project> ProjectsToEdit => Projects
        .Where(p => p.Status is ProjectStatus.ToDo or ProjectStatus.Editing)
        .OrderByDescending(p => p.Status == ProjectStatus.Editing)
        .ThenByDescending(p => p.LastUsed)
        .ToArray();

    public IReadOnlyList<VideoToUpload> VideosToUpload => Projects
        .Where(p => p.Status != ProjectStatus.OnHold)
        .SelectMany(p => p.Videos.Where(v => v.Status == VideoStatus.Exported).Select(v => new VideoToUpload(p, v)))
        .OrderByDescending(v => v.Video.File!.RecordedAt)
        .ToArray();

    public IReadOnlyList<Project> RecentProjects => Projects.OrderByDescending(p => p.LastUsed).ToArray();

    public IReadOnlyList<Project> DamagedProjects => Projects.Where(p => p.Error is not null).ToArray();

    public static LibraryOverview Load(ClipShelfSettings settings)
    {
        var games = GameLibrary.Scan(settings);
        return new LibraryOverview(games, games.SelectMany(g => ProjectLibrary.GetProjects(settings, g.Name)).ToArray());
    }
}
