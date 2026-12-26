namespace ClipShelf.Core;

public sealed record ClipShelfSettings
{
    public string? LibraryFolder { get; init; }

    public string InboxFolderName { get; init; } = "Raw";
}
