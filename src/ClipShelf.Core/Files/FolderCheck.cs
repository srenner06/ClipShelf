namespace ClipShelf.Core.Files;

public static class FolderCheck
{
    internal const string ProbePrefix = ".clipshelf-check-";

    private static readonly TimeSpan MaximumWait = TimeSpan.FromSeconds(2);

    public static IReadOnlyList<string> FindReachable(IReadOnlyList<string> folders)
    {
        var checks = folders.Select(f => Task.Run(() => Directory.Exists(f))).ToArray();
        Task.WaitAll(checks, MaximumWait);
        return folders.Where((_, i) => checks[i].IsCompleted && checks[i].Result).ToArray();
    }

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
