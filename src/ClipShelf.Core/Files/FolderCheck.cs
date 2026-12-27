namespace ClipShelf.Core.Files;

public static class FolderCheck
{
    internal const string ProbePrefix = ".clipshelf-check-";

    public static bool CanWrite(string folder)
    {
        var probe = Path.Combine(folder, $"{ProbePrefix}{Guid.NewGuid():N}");
        try
        {
            using var stream = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 0, FileOptions.DeleteOnClose);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
