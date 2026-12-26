namespace ClipShelf.UI;

public sealed record LibraryFilter<T>(string Name, Func<T, bool> Matches);
