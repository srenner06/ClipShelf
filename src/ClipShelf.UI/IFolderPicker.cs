namespace ClipShelf.UI;

public interface IFolderPicker
{
    Task<string?> PickFolderAsync(string title, string? currentFolder);
}
