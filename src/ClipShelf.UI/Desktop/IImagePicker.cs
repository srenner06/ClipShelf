namespace ClipShelf.UI.Desktop;

public interface IImagePicker
{
    Task<byte[]?> PickFileAsync();

    byte[]? GetFromClipboard();
}
