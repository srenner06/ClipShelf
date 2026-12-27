using ClipShelf.UI.Desktop;

namespace ClipShelf.App.Desktop;

internal sealed class WindowsProgramPicker : IProgramPicker
{
    public Task<string?> PickProgramAsync(string title, string? currentPath) => NativeDialog.ShowAsync(owner =>
    {
        using var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = $"{Texts.Programs} (*.exe)|*.exe",
            InitialDirectory = Path.GetDirectoryName(currentPath) ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        };

        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
    });
}
