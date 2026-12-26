namespace ClipShelf.Core;

public static class SettingsValidator
{
    public static string? GetFolderNameError(ClipShelfSettings settings)
    {
        var names = new[] { settings.InboxFolderName, settings.ProjectsFolderName, settings.UnusedFolderName };

        return names.Append(settings.FootageFolderName).Select(ItemName.GetError).FirstOrDefault(e => e is not null)
            ?? (names.Select(n => n.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() < names.Length
                ? "New recordings, projects and unused clips need different folder names."
                : null);
    }

    public static string? GetUnusedFolderError(ClipShelfSettings settings)
    {
        if (settings.UnusedClips != UnusedClips.OtherFolder)
            return null;

        if (string.IsNullOrWhiteSpace(settings.OtherUnusedFolder))
            return "Choose a folder for unused clips.";

        return settings.LibraryFolder is { } library && IsSameOrInside(settings.OtherUnusedFolder, library)
            ? "Choose a folder outside your recordings folder."
            : null;
    }

    private static bool IsSameOrInside(string folder, string parent)
    {
        var relative = Path.GetRelativePath(parent, folder);
        return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }
}
