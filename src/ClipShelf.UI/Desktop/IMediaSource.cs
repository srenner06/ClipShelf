namespace ClipShelf.UI.Desktop;

public interface IMediaSource
{
    bool TryChangeFolder(string libraryFolder);

    string? GetUrl(string path, long version = 0);
}
