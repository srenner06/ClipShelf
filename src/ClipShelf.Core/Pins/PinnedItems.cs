using ClipShelf.Core.Covers;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Pins;

public static class PinnedItems
{
    public static IReadOnlyList<PinnedItem> Find(ClipShelfSettings settings, IEnumerable<string> folders)
    {
        if (settings.LibraryFolder is not { } library)
            return [];

        return folders
            .Where(Directory.Exists)
            .Select(folder => ToItem(settings, folder, Path.GetRelativePath(library, folder).Split(Path.DirectorySeparatorChar)))
            .OfType<PinnedItem>()
            .OrderBy(item => item.Project is not null)
            .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    private static PinnedItem? ToItem(ClipShelfSettings settings, string folder, string[] segments)
    {
        if (segments[0] is "." or "..")
            return null;

        if (segments.Length == 1)
            return new PinnedItem(segments[0], null, folder, CoverStore.Find(folder));

        if (segments.Length != 3 || !string.Equals(segments[1], settings.ProjectsFolderName, StringComparison.OrdinalIgnoreCase))
            return null;

        return new PinnedItem(segments[0], segments[2], folder, ProjectLibrary.GetProject(settings, segments[0], segments[2]).Picture);
    }
}
