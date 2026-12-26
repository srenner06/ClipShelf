namespace ClipShelf.Core;

public sealed record ClipShelfSettings
{
    public string? LibraryFolder { get; init; }

    public string InboxFolderName { get; init; } = "Raw";

    public string VideosFolderName { get; init; } = "Videos";

    public string FootageFolderName { get; init; } = "Footage";

    public string KeepFolderName { get; init; } = "Keep";
}
