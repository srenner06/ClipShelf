namespace ClipShelf.Core.Pins;

public sealed record PinData
{
    public IReadOnlyList<string> Folders { get; init; } = [];
}
