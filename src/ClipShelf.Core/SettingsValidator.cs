namespace ClipShelf.Core;

public static class SettingsValidator
{
    public static string? GetFolderNameError(ClipShelfSettings settings)
    {
        var names = new[] { settings.InboxFolderName, settings.ProjectsFolderName, settings.FootageFolderName };

        return names.Select(ItemName.GetError).FirstOrDefault(e => e is not null)
            ?? (IsSameName(settings.InboxFolderName, settings.ProjectsFolderName)
                ? "New recordings and projects need different folder names."
                : null);
    }

    public static string? GetUnusedFolderError(ClipShelfSettings settings) => settings.UnusedClips switch
    {
        UnusedClips.GameFolder => GetGameFolderError(settings),
        UnusedClips.OtherFolder => GetOtherFolderError(settings),
        _ => null,
    };

    private static string? GetGameFolderError(ClipShelfSettings settings) =>
        ItemName.GetError(settings.UnusedFolderName)
        ?? (IsSameName(settings.UnusedFolderName, settings.InboxFolderName) || IsSameName(settings.UnusedFolderName, settings.ProjectsFolderName)
            ? "This folder is already used for new recordings or projects. Choose another name."
            : null);

    private static string? GetOtherFolderError(ClipShelfSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.OtherUnusedFolder))
            return "Choose a folder for unused clips.";

        return settings.LibraryFolder is { } library && IsSameOrInside(settings.OtherUnusedFolder, library)
            ? "Choose a folder outside your recordings folder."
            : null;
    }

    private static bool IsSameName(string first, string second) => first.Trim().Equals(second.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool IsSameOrInside(string folder, string parent)
    {
        var relative = Path.GetRelativePath(parent, folder);
        return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }
}
