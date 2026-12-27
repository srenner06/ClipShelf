namespace ClipShelf.Core;

public sealed record GameCover(string GameName, Uri PreviewUri, Uri ImageUri, bool IsOlder = false);
