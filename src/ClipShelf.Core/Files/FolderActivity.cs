namespace ClipShelf.Core.Files;

public static class FolderActivity
{
    public static void MarkUsed(string folder)
    {
        try
        {
            Directory.SetLastWriteTimeUtc(folder, DateTime.UtcNow);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    internal static DateTime GetLastUsed(string folder, string subfolder)
    {
        var folderDates = new[] { Directory.GetLastWriteTimeUtc(folder), Directory.GetLastWriteTimeUtc(subfolder) };
        var directory = new DirectoryInfo(folder);
        if (!directory.Exists)
            return folderDates.Max();

        return directory
            .EnumerateFiles("*", new EnumerationOptions { IgnoreInaccessible = true })
            .Select(f => f.LastWriteTimeUtc)
            .Concat(folderDates)
            .Max();
    }

    internal static void DeleteIfEmpty(IReadOnlyList<string> folders)
    {
        foreach (var folder in folders.Reverse())
        {
            try
            {
                Directory.Delete(folder);
            }
            catch (IOException)
            {
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }
        }
    }
}
