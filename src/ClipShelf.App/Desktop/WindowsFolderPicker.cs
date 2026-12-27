using ClipShelf.UI.Desktop;

namespace ClipShelf.App.Desktop;

internal sealed class WindowsFolderPicker : IFolderPicker
{
    public Task<string?> PickFolderAsync(string title, string? currentFolder) => NativeDialog.ShowAsync(owner =>
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = title,
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
            SelectedPath = currentFolder ?? "",
        };

        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.SelectedPath : null;
    });
}
