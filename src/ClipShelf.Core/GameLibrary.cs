namespace ClipShelf.Core;

public static class GameLibrary
{
    public static IReadOnlyList<Game> Scan(ClipShelfSettings settings)
    {
        var library = GetLibraryFolder(settings);
        var unsortedClips = InboxScanner.Scan(library, settings.InboxFolderName).ToLookup(r => r.Game);

        return new DirectoryInfo(library)
            .EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = false })
            .Select(folder => ToGame(settings, folder.Name, unsortedClips[folder.Name].Count()))
            .OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    public static Game GetGame(ClipShelfSettings settings, string name)
    {
        var folder = GetFolder(settings, name);
        if (!Directory.Exists(folder))
            throw new SortException($"{name} is no longer there. It may have been moved or renamed.");

        return ToGame(settings, name, MediaFiles.FindRecordings(Path.Combine(folder, settings.InboxFolderName), name).Count);
    }

    public static string GetFolder(ClipShelfSettings settings, string game) => Path.Combine(GetLibraryFolder(settings), game);

    public static void Create(ClipShelfSettings settings, string name)
    {
        if (ItemName.GetError(name) is { } error)
            throw new SortException(error);

        var folder = GetFolder(settings, name.Trim());
        if (Path.Exists(folder))
            throw new SortException($"{name.Trim()} already exists.");

        CreateFolders(settings, folder);
    }

    public static void SetUp(ClipShelfSettings settings, string game)
    {
        var folder = GetFolder(settings, game);
        if (!Directory.Exists(folder))
            throw new SortException($"{game} is no longer there. Refresh the list.");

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
            GetGameFolders(settings, folder).All(Directory.Exists),
            projects.Select(p => p.LastUsed).Append(FolderActivity.GetLastUsed(folder, Path.Combine(folder, settings.InboxFolderName))).Max(),
            CoverStore.Find(folder));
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
