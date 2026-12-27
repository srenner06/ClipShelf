namespace ClipShelf.Core.YouTube;

public sealed record YouTubeSnapshot
{
    public string Title { get; init; } = "";

    public string Description { get; init; } = "";

    public DateTime FetchedAt { get; init; }
}
