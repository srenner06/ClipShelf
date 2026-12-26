using ClipShelf.UI;

namespace ClipShelf.App;

internal sealed class WindowsFolderPicker : IFolderPicker
{
    public Task<string?> PickFolderAsync(string title, string? currentFolder)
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
                    Description = title,
                    UseDescriptionForTitle = true,
                    ShowNewFolderButton = true,
                    SelectedPath = currentFolder ?? "",
                };

                if (dialog.ShowDialog(owner) == DialogResult.OK)
                    result.SetResult(dialog.SelectedPath);
                else
                    result.SetResult(null);
            }
            catch (Exception ex)
            {
                result.SetException(ex);
            }
        });

        return result.Task;
    }
}
