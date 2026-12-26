namespace ClipShelf.UI;

public interface IImagePicker
{
    Task<byte[]?> PickFileAsync();

    byte[]? GetFromClipboard();
}
