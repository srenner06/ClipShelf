using ClipShelf.Core.Files;
using ClipShelf.UI.Desktop;

namespace ClipShelf.App.Desktop;

internal sealed class WindowsVideoPicker : IVideoPicker
{
    public async Task<IReadOnlyList<string>> PickVideosAsync(string title, string? folder) => await NativeDialog.ShowAsync(owner =>
    {
        using var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = $"{Texts.Videos}|{MediaFiles.VideoPattern}",
            InitialDirectory = folder ?? "",
            Multiselect = true,
        };

        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileNames : null;
    }) ?? [];
}
