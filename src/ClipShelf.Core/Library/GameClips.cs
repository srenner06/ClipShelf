using ClipShelf.Core.Covers;

namespace ClipShelf.Core.Library;

public sealed record GameClips(string Game, ImageFile? Cover, int Count);
