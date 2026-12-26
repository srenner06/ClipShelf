namespace ClipShelf.Core;

public static class GameLibrary
{
    public static IReadOnlyList<Game> Scan(ClipShelfSettings settings)
    {
        var library = GetLibraryFolder(settings);
        var unsortedClips = InboxScanner.Scan(library, settings.InboxFolderName).ToLookup(r => r.Game);

        return new DirectoryInfo(library)
            .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = false })
            .Select(folder => new Game(
                folder.Name,
                unsortedClips[folder.Name].Count(),
                ClipSorter.GetProjectNames(settings, folder.Name).Count,
                GetGameFolders(settings, folder.FullName).All(Directory.Exists)))
            .OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    public static void Create(ClipShelfSettings settings, string name)
    {
        if (ItemName.GetError(name) is { } error)
            throw new SortException(error);

        var folder = Path.Combine(GetLibraryFolder(settings), name.Trim());
        if (Path.Exists(folder))
            throw new SortException($"{name.Trim()} already exists.");

        CreateFolders(settings, folder);
    }

    public static void SetUp(ClipShelfSettings settings, string game)
    {
        var folder = Path.Combine(GetLibraryFolder(settings), game);
        if (!Directory.Exists(folder))
            throw new SortException($"{game} is no longer there. Refresh the list.");

        CreateFolders(settings, folder);
    }

    private static string GetLibraryFolder(ClipShelfSettings settings) =>
        settings.LibraryFolder ?? throw new SortException("Choose a recordings folder first.");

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
            throw FileError.ToSortException("The folders could not be created", ex);
        }
    }
}
