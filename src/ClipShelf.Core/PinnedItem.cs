namespace ClipShelf.Core;

public sealed record PinnedItem(string Game, string? Project, string Folder, ImageFile? Picture)
{
    public string Name => Project ?? Game;
}
