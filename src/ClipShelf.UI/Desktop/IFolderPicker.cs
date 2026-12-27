namespace ClipShelf.UI.Desktop;

public interface IFolderPicker
{
    Task<string?> PickFolderAsync(string title, string? currentFolder);
}
