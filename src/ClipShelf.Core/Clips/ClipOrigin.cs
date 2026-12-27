using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Clips;

public static class ClipOrigin
{
    public static string FindRoot(ClipShelfSettings settings, string clipPath) =>
        settings.ClipFolders.Where(f => SettingsValidator.IsSameOrInside(clipPath, f)).MaxBy(f => f.Length)
        ?? Path.GetDirectoryName(clipPath)!;

    public static string GetMomentsFolder(ClipShelfSettings settings, string clipPath)
    {
        var root = FindRoot(settings, clipPath);
        var segments = Path.GetRelativePath(root, clipPath).Split(Path.DirectorySeparatorChar);
        return segments.Length > 1 ? Path.Combine(root, segments[0]) : root;
    }
}
