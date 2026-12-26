namespace ClipShelf.Core;

public sealed record PinData
{
    public IReadOnlyList<string> Folders { get; init; } = [];
}
