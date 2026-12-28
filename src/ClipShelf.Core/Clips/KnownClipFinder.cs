using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Clips;

internal static class KnownClipFinder
{
    private static readonly TimeSpan TimeTolerance = TimeSpan.FromSeconds(2);

    public static IReadOnlyList<string> DescribeKnown(ClipShelfSettings settings, IReadOnlyList<Recording> videos)
    {
        var clipsBySize = FindClips(settings).ToLookup(c => c.SizeInBytes);
        var descriptions = new List<string>();
        foreach (var video in videos)
        {
            if (clipsBySize[video.SizeInBytes].FirstOrDefault(c => IsSameRecording(c, video)) is not { } clip)
                continue;

            var description = DescribePlace(settings, clip, video.FileName);
            descriptions.Add(IsSameText(clip.FileName, video.FileName) ? description : $"{description} {Texts.KnownAs.With(clip.FileName)}");
        }

        return descriptions;
    }

    private static IEnumerable<Recording> FindClips(ClipShelfSettings settings)
    {
        var libraryClips = MediaFiles.FindRecordings(settings.LibraryFolder!, "");
        var newClips = FolderCheck.FindReachable(settings.RecordingFolders).SelectMany(folder => InboxScanner.ScanRecordingFolder(settings, folder));
        var archivedClips = settings.ArchiveFolder is { } archiveFolder && FolderCheck.FindReachable([archiveFolder]).Count > 0
            ? MediaFiles.FindRecordings(archiveFolder, "")
            : [];
        return libraryClips.Concat(newClips).Concat(archivedClips);
    }

    private static bool IsSameRecording(Recording clip, Recording video) =>
        !IsSameText(clip.FullPath, video.FullPath)
        && (IsSameText(clip.FileName, video.FileName)
            || (File.GetLastWriteTimeUtc(clip.FullPath) - File.GetLastWriteTimeUtc(video.FullPath)).Duration() <= TimeTolerance);

    private static string DescribePlace(ClipShelfSettings settings, Recording clip, string name)
    {
        if (settings.ArchiveFolder is { } archiveFolder && SettingsValidator.IsSameOrInside(clip.FullPath, archiveFolder))
            return Texts.KnownInArchive.With(name);

        if (!SettingsValidator.IsSameOrInside(clip.FullPath, settings.LibraryFolder!))
            return Texts.KnownInInbox.With(name);

        var folders = Path.GetRelativePath(settings.LibraryFolder!, Path.GetDirectoryName(clip.FullPath)!).Split(Path.DirectorySeparatorChar);
        if (folders.Length > 2 && IsSameText(folders[1], settings.ProjectsFolderName))
            return Texts.KnownInProject.With(name, folders[2], folders[0]);

        return folders.Length > 1 && !IsSameText(folders[1], settings.InboxFolderName)
            ? Texts.KnownInFolder.With(name, string.Join(" › ", folders))
            : Texts.KnownInInbox.With(name);
    }

    private static bool IsSameText(string first, string second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}
