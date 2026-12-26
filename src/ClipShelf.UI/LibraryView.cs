using ClipShelf.Core;
using MudBlazor;

namespace ClipShelf.UI;

public sealed class LibraryView
{
    private readonly SettingsStore _settingsStore;
    private readonly ISnackbar _snackbar;

    public LibraryView(SettingsStore settingsStore, ISnackbar snackbar)
    {
        _settingsStore = settingsStore;
        _snackbar = snackbar;
        Sort = settingsStore.Load().LibrarySort;
    }

    public static IReadOnlyList<LibraryFilter<Game>> GameFilters { get; } =
    [
        new("All", _ => true),
        new("To sort", game => game.UnsortedClips > 0),
        new("Open projects", game => game.OpenProjects > 0),
    ];

    public static IReadOnlyList<LibraryFilter<Project>> ProjectFilters { get; } =
    [
        new("All", _ => true),
        new("Open", project => project.IsOpen),
        new("To do", project => project.Status == ProjectStatus.ToDo),
        new("Editing", project => project.Status == ProjectStatus.Editing),
        new("Exported", project => project.Status == ProjectStatus.Exported),
        new("Uploaded", project => project.Status == ProjectStatus.Uploaded),
        new("On hold", project => project.Status == ProjectStatus.OnHold),
    ];

    public LibrarySort Sort { get; private set; }

    public string GameFilter { get; set; } = "All";

    public string ProjectFilter { get; set; } = "All";

    public string AllProjectsFilter { get; set; } = "All";

    public string LastPage { get; set; } = LibraryLinks.Library;

    public OpenedProject? LastProject { get; set; }

    public string? BoardGame { get; set; }

    public string? BoardTag { get; set; }

    public bool ShowsOnHold { get; set; }

    public void ChangeSort(LibrarySort sort)
    {
        Sort = sort;
        try
        {
            _settingsStore.Save(_settingsStore.Load() with { LibrarySort = sort });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _snackbar.Add($"The sorting could not be saved: {ex.Message}", Severity.Error);
        }
    }

    public IEnumerable<Game> Arrange(IReadOnlyList<Game> games) =>
        Arrange(games, GetSelected(GameFilters, games, GameFilter), game => game.Name, game => game.LastUsed);

    public IEnumerable<Project> Arrange(IReadOnlyList<Project> projects, string filterName) =>
        Arrange(projects, GetSelected(ProjectFilters, projects, filterName), project => project.Name, project => project.LastUsed);

    public static LibraryFilter<T> GetSelected<T>(IReadOnlyList<LibraryFilter<T>> filters, IReadOnlyList<T> items, string name) =>
        filters.FirstOrDefault(f => f.Name == name && items.Any(f.Matches)) ?? filters[0];

    private IEnumerable<T> Arrange<T>(IEnumerable<T> items, LibraryFilter<T> filter, Func<T, string> getName, Func<T, DateTime> getLastUsed)
    {
        var byName = items.Where(filter.Matches).OrderBy(getName, StringComparer.CurrentCultureIgnoreCase);
        return Sort == LibrarySort.Name ? byName : byName.OrderByDescending(getLastUsed);
    }
}
