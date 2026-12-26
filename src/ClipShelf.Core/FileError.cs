namespace ClipShelf.Core;

public static class FileError
{
    private const string BlockedMessage =
        "Windows didn't allow this change. If ransomware protection is on, ClipShelf needs your permission to change files here.";

    public static bool IsBlocked(Exception exception) => exception is UnauthorizedAccessException or FileNotFoundException;

    public static string Describe(Exception exception) => IsBlocked(exception) ? BlockedMessage : exception.Message;

    public static SortException ToSortException(string problem, Exception exception) =>
        new($"{problem}: {Describe(exception)}", exception) { IsBlocked = IsBlocked(exception) };
}
