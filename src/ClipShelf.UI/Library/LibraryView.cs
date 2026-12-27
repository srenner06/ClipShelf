using ClipShelf.Core;
using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Pins;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;
using MudBlazor;

namespace ClipShelf.UI.Library;

public sealed class LibraryView
{
    private readonly SettingsStore _settingsStore;
    private readonly PinStore _pins;
    private readonly ISnackbar _snackbar;

    public LibraryView(SettingsStore settingsStore, PinStore pins, ISnackbar snackbar)
    {
        _settingsStore = settingsStore;
        _pins = pins;
        _snackbar = snackbar;
        Sort = settingsStore.Load().LibrarySort;
    }

    public static IReadOnlyList<LibraryFilter<Game>> GameFilters { get; } =
    [
        new("all", () => Texts.FilterAll, _ => true),
        new("to-sort", () => Texts.ToSort, game => game.UnsortedClips > 0),
        new("open", () => Texts.FilterOpenProjects, game => game.OpenProjects > 0),
    ];

    public static IReadOnlyList<LibraryFilter<Project>> ProjectFilters { get; } =
    [
        new("all", () => Texts.FilterAll, _ => true),
        new("open", () => Texts.FilterOpen, project => project.IsOpen),
        new("to-do", () => Texts.StatusToDo, project => project.Status == ProjectStatus.ToDo),
        new("editing", () => Texts.StatusEditing, project => project.Status == ProjectStatus.Editing),
        new("to-upload", () => Texts.ToUpload, project => project.Status == ProjectStatus.ToUpload),
        new("done", () => Texts.StatusDone, project => project.Status == ProjectStatus.Done),
        new("on-hold", () => Texts.OnHold, project => project.Status == ProjectStatus.OnHold),
    ];

    public LibrarySort Sort { get; private set; }

    public string GameFilter { get; set; } = "all";

    public string ProjectFilter { get; set; } = "all";

    public string AllProjectsFilter { get; set; } = "all";

    public string LastPage { get; set; } = LibraryLinks.Games;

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
            _snackbar.Add(Texts.SortingNotSaved.With(FileError.Describe(ex)), Severity.Error);
        }
    }

    public IEnumerable<Game> Arrange(IReadOnlyList<Game> games) =>
        Arrange(games, GetSelected(GameFilters, games, GameFilter), game => game.Folder, game => game.Name, game => game.LastUsed);

    public IEnumerable<Project> Arrange(IReadOnlyList<Project> projects, string filterKey) =>
        Arrange(projects, GetSelected(ProjectFilters, projects, filterKey), project => project.Folder, project => project.Name, project => project.LastUsed);

    public static LibraryFilter<T> GetSelected<T>(IReadOnlyList<LibraryFilter<T>> filters, IReadOnlyList<T> items, string key) =>
        filters.FirstOrDefault(f => f.Key == key && items.Any(f.Matches)) ?? filters[0];

    private IEnumerable<T> Arrange<T>(
        IEnumerable<T> items,
        LibraryFilter<T> filter,
        Func<T, string> getFolder,
        Func<T, string> getName,
        Func<T, DateTime> getLastUsed)
    {
        var pinnedFirst = items.Where(filter.Matches).OrderByDescending(item => _pins.IsPinned(getFolder(item)));
        var sorted = Sort == LibrarySort.Name ? pinnedFirst : pinnedFirst.ThenByDescending(getLastUsed);
        return sorted.ThenBy(getName, StringComparer.CurrentCultureIgnoreCase);
    }
}
