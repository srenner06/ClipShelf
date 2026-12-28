namespace ClipShelf.Core.Clips;

public sealed class SortException : Exception
{
    public SortException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }

    public bool IsBlocked { get; init; }

    public bool HasNoRecycleBin { get; init; }
}
