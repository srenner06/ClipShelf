namespace ClipShelf.UI.Desktop;

public interface IVideoInfo
{
    double? GetFrameRate(string path);

    TimeSpan? GetLength(string path);

    byte[]? GetPicture(string path, int width, int height);
}
