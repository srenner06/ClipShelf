using ClipShelf.Core;

namespace ClipShelf.UI;

public interface IMediaSource
{
    bool TryChangeFolder(string libraryFolder);

    string GetUrl(string libraryFolder, Recording recording);
}
