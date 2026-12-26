using ClipShelf.UI;

namespace ClipShelf.App;

internal sealed class WindowsFolderPicker : IFolderPicker
{
    public Task<string?> PickFolderAsync(string? currentFolder)
    {
        var owner = Application.OpenForms.OfType<MainForm>().Single();
        var result = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);

        // WebView2 can freeze if a dialog opens inside one of its events.
        owner.BeginInvoke(() =>
        {
            try
            {
                using var dialog = new FolderBrowserDialog
                {
                    Description = "Choose the folder that contains your game folders",
                    UseDescriptionForTitle = true,
                    ShowNewFolderButton = false,
                    SelectedPath = currentFolder ?? "",
                };
                result.SetResult(dialog.ShowDialog(owner) == DialogResult.OK ? dialog.SelectedPath : null);
            }
            catch (Exception ex)
            {
                result.SetException(ex);
            }
        });

        return result.Task;
    }
}
