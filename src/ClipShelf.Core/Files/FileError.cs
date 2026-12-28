using ClipShelf.Core.Clips;

namespace ClipShelf.Core.Files;

public static class FileError
{
    private const int SharingViolation = 32;
    private const int DiskFull = 112;

    public static bool IsBlocked(Exception exception) => exception is UnauthorizedAccessException or FileNotFoundException;

    public static string Describe(Exception exception)
    {
        if (IsBlocked(exception))
            return Texts.ChangeBlocked;

        return (exception.HResult & 0xFFFF) switch
        {
            SharingViolation => Texts.FileInUse,
            DiskFull => Texts.DiskFull,
            _ => exception.Message,
        };
    }

    public static SortException ToSortException(string problem, Exception exception) =>
        exception is RecycleBinRefusedException
            ? new(exception.Message, exception) { HasNoRecycleBin = true }
            : new($"{problem}: {Describe(exception)}", exception) { IsBlocked = IsBlocked(exception) };
}
