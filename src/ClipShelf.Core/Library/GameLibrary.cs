using ClipShelf.Core.Clips;
using ClipShelf.Core.Covers;
using ClipShelf.Core.Files;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Library;

public static class GameLibrary
{
    public static IReadOnlyList<Game> Scan(ClipShelfSettings settings) => Scan(settings, InboxScanner.Scan(settings));

    internal static IReadOnlyList<Game> Scan(ClipShelfSettings settings, IReadOnlyList<Recording> clips)
    {
        var library = GetLibraryFolder(settings);
        var unsortedClips = clips.ToLookup(r => r.Game);

        return new DirectoryInfo(library)
            .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = false })
            .Where(folder => IsGameFolder(folder, settings.ProjectsFolderName))
            .Select(folder => ToGame(settings, folder.Name, unsortedClips[folder.Name].Count()))
            .OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    public static Game GetGame(ClipShelfSettings settings, string name)
    {
        var folder = GetFolder(settings, name);
        if (!Directory.Exists(folder))
            throw new SortException(Texts.ItemGone.With(name));

        return ToGame(settings, name, InboxScanner.Scan(settings).Count(r => r.Game.Equals(name, StringComparison.OrdinalIgnoreCase)));
    }

    public static string GetFolder(ClipShelfSettings settings, string game) => Path.Combine(GetLibraryFolder(settings), game);

    public static IReadOnlyList<Choice> GetChoices(ClipShelfSettings settings) =>
        GetNames(settings)
            .Select(name => new Choice(name, CoverStore.Find(GetFolder(settings, name))))
            .OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

    public static IReadOnlyList<Recording> AssignGame(ClipShelfSettings settings, IReadOnlyList<Recording> recordings, string game)
    {
        var name = GetNames(settings).FirstOrDefault(n => n.Equals(game.Trim(), StringComparison.OrdinalIgnoreCase));
        if (name is null && ItemName.GetError(game) is { } error)
            throw new SortException(error);

        return recordings.Select(r => r with { Game = name ?? game.Trim() }).ToArray();
    }

    public static void Create(ClipShelfSettings settings, string name)
    {
        if (ItemName.GetError(name) is { } error)
            throw new SortException(error);

        var folder = GetFolder(settings, name.Trim());
        if (Path.Exists(folder))
            throw new SortException(Texts.AlreadyExists.With(name.Trim()));

        CreateFolders(settings, folder);
    }

    public static void SetUp(ClipShelfSettings settings, string game)
    {
        var folder = GetFolder(settings, game);
        if (!Directory.Exists(folder))
            throw new SortException(Texts.GoneRefresh.With(game));

        CreateFolders(settings, folder);
    }

    private static Game ToGame(ClipShelfSettings settings, string name, int unsortedClips)
    {
        var folder = GetFolder(settings, name);
        var projects = ProjectLibrary.GetProjects(settings, name);
        return new Game(
            name,
            folder,
            unsortedClips,
            projects.Count,
            projects.Count(p => p.IsOpen),
            Directory.Exists(Path.Combine(folder, settings.ProjectsFolderName)),
            projects.Select(p => p.LastUsed).Append(FolderActivity.GetLastUsed(folder, Path.Combine(folder, settings.InboxFolderName))).Max(),
            CoverStore.Find(folder));
    }

    internal static IEnumerable<string> GetNames(ClipShelfSettings settings) =>
        new DirectoryInfo(GetLibraryFolder(settings))
            .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = true })
            .Where(folder => IsGameFolder(folder, settings.ProjectsFolderName))
            .Select(folder => folder.Name);

    internal static bool IsGameFolder(DirectoryInfo folder, string projectsFolderName) =>
        !GameNameFinder.IsRecorderFolder(folder.Name) || Directory.Exists(Path.Combine(folder.FullName, projectsFolderName));

    private static string GetLibraryFolder(ClipShelfSettings settings) =>
        settings.LibraryFolder ?? throw new SortException(Texts.ChooseLibraryFirst);

    private static string[] GetGameFolders(ClipShelfSettings settings, string gameFolder) =>
    [
        Path.Combine(gameFolder, settings.InboxFolderName),
        Path.Combine(gameFolder, settings.ProjectsFolderName),
    ];

    private static void CreateFolders(ClipShelfSettings settings, string gameFolder)
    {
        try
        {
            foreach (var folder in GetGameFolders(settings, gameFolder))
                Directory.CreateDirectory(folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(Texts.FoldersNotCreated, ex);
        }
    }
}
