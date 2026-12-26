namespace ClipShelf.Core;

public static class SettingsValidator
{
    private const string OutsideLibrary = "Choose a folder outside your recordings folder.";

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

    public static string? GetArchiveFolderError(ClipShelfSettings settings) =>
        settings.ArchiveFolder is { } folder && IsInLibrary(settings, folder) ? OutsideLibrary : null;

    internal static bool IsInLibrary(ClipShelfSettings settings, string path) =>
        settings.LibraryFolder is { } library && IsSameOrInside(path, library);

    private static string? GetGameFolderError(ClipShelfSettings settings) =>
        ItemName.GetError(settings.UnusedFolderName)
        ?? (IsSameName(settings.UnusedFolderName, settings.InboxFolderName) || IsSameName(settings.UnusedFolderName, settings.ProjectsFolderName)
            ? "This folder is already used for new recordings or projects. Choose another name."
            : null);

    private static string? GetOtherFolderError(ClipShelfSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.OtherUnusedFolder))
            return "Choose a folder for unused clips.";

        return IsInLibrary(settings, settings.OtherUnusedFolder) ? OutsideLibrary : null;
    }

    private static bool IsSameName(string first, string second) => first.Trim().Equals(second.Trim(), StringComparison.OrdinalIgnoreCase);

    internal static bool IsSameOrInside(string path, string folder)
    {
        var relative = Path.GetRelativePath(folder, path);
        return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }
}
