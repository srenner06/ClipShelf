namespace ClipShelf.UI.Desktop;

public interface IMediaSource
{
    bool TryAddFolders(IReadOnlyList<string> folders);

    string? GetUrl(string path, long version = 0);
}
