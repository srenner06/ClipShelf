using ClipShelf.Core.Covers;

namespace ClipShelf.Core.Pins;

public sealed record PinnedItem(string Game, string? Project, string Folder, ImageFile? Picture)
{
    public string Name => Project ?? Game;
}
