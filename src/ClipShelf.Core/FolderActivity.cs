namespace ClipShelf.Core;

internal static class FolderActivity
{
    public static DateTime GetLastUsed(params string[] folders) => folders.Select(Directory.GetLastWriteTimeUtc).Max();
}
