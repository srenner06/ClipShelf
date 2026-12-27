namespace ClipShelf.UI.Library;

public sealed record LibraryFilter<T>(string Key, Func<string> GetName, Func<T, bool> Matches)
{
    public string Name => GetName();
}
