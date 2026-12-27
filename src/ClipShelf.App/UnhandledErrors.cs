using ClipShelf.App.Desktop;
using ClipShelf.Core.Errors;

namespace ClipShelf.App;

internal sealed class UnhandledErrors
{
    private readonly ErrorLog _log;
    private readonly ErrorDialog _dialog;
    private bool _isDialogOpen;

    public UnhandledErrors(ErrorLog log, ErrorDialog dialog)
    {
        _log = log;
        _dialog = dialog;
    }

    public void Watch()
    {
        Application.ThreadException += (_, e) => ShowLater(_log.Write(e.Exception));
        TaskScheduler.UnobservedTaskException += (_, e) => _log.Write(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
                _dialog.Show(_log.Write(exception));
        };
    }

    private void ShowLater(ErrorReport report)
    {
        if (Application.OpenForms.OfType<MainForm>().FirstOrDefault() is not { IsHandleCreated: true } form)
        {
            Show(report);
            return;
        }

        // WebView2 can freeze if a dialog opens inside one of its events.
        form.BeginInvoke(() => Show(report));
    }

    private void Show(ErrorReport report)
    {
        if (_isDialogOpen)
            return;

        _isDialogOpen = true;
        try
        {
            _dialog.Show(report);
        }
        finally
        {
            _isDialogOpen = false;
        }
    }
}
