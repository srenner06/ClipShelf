using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;

namespace ClipShelf.Core.Settings;

public static class SettingsValidator
{
    public static string? GetFolderNameError(ClipShelfSettings settings)
    {
        var names = new[] { settings.InboxFolderName, settings.ProjectsFolderName, settings.FootageFolderName };

        return names.Select(ItemName.GetError).FirstOrDefault(e => e is not null)
            ?? (IsSameName(settings.InboxFolderName, settings.ProjectsFolderName)
                ? Texts.NamesMustDiffer
                : null);
    }

    public static string? GetUnusedFolderError(ClipShelfSettings settings) => settings.UnusedClips switch
    {
        UnusedClips.GameFolder => GetGameFolderError(settings),
        UnusedClips.Archive => settings.ArchiveFolder is null ? Texts.ChooseArchiveFirst : GetArchiveFolderError(settings),
        _ => null,
    };

    public static string? GetArchiveFolderError(ClipShelfSettings settings) =>
        settings.ArchiveFolder is { } folder && IsInLibrary(settings, folder) ? Texts.OutsideLibrary : null;

    public static string? GetRecordingFoldersError(ClipShelfSettings settings) =>
        settings.RecordingFolders.Select(f => GetRecordingFolderError(settings, f)).FirstOrDefault(e => e is not null);

    public static string? GetRecordingFolderError(ClipShelfSettings settings, string folder)
    {
        if (IsInLibrary(settings, folder))
            return Texts.RecordingFolderInLibrary;

        return settings.ArchiveFolder is { } archive && IsSameOrInside(folder, archive) ? Texts.RecordingFolderInArchive : null;
    }

    internal static bool IsInLibrary(ClipShelfSettings settings, string path) =>
        settings.LibraryFolder is { } library && IsSameOrInside(path, library);

    private static string? GetGameFolderError(ClipShelfSettings settings) =>
        ItemName.GetError(settings.UnusedFolderName)
        ?? (IsSameName(settings.UnusedFolderName, settings.InboxFolderName) || IsSameName(settings.UnusedFolderName, settings.ProjectsFolderName)
            ? Texts.FolderNameUsed
            : null);

    private static bool IsSameName(string first, string second) => first.Trim().Equals(second.Trim(), StringComparison.OrdinalIgnoreCase);

    public static bool IsSameOrInside(string path, string folder)
    {
        var relative = Path.GetRelativePath(folder, path);
        return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }
}
