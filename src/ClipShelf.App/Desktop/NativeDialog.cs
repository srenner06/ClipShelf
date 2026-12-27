namespace ClipShelf.App.Desktop;

internal static class NativeDialog
{
    public static Task<T?> ShowAsync<T>(Func<IWin32Window, T?> show)
        where T : class
    {
        var owner = Application.OpenForms.OfType<MainForm>().Single();
        var result = new TaskCompletionSource<T?>(TaskCreationOptions.RunContinuationsAsynchronously);

        // WebView2 can freeze if a dialog opens inside one of its events.
        owner.BeginInvoke(() =>
        {
            try
            {
                result.SetResult(show(owner));
            }
            catch (Exception ex)
            {
                result.SetException(ex);
            }
        });

        return result.Task;
    }
}
