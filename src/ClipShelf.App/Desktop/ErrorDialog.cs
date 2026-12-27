using ClipShelf.Core.Clips;
using ClipShelf.Core.Errors;
using ClipShelf.UI.Desktop;

namespace ClipShelf.App.Desktop;

internal sealed class ErrorDialog
{
    private readonly IDesktop _desktop;
    private readonly ErrorReportSender _sender;

    public ErrorDialog(IDesktop desktop, ErrorReportSender sender)
    {
        _desktop = desktop;
        _sender = sender;
    }

    public void Show(ErrorReport report)
    {
        KeepUpdatesOnThisThread();

        var send = new TaskDialogButton(Texts.SendReport, allowCloseDialog: false);
        var openIssue = new TaskDialogButton(Texts.ReportOnGitHub, allowCloseDialog: false);
        var copy = new TaskDialogButton(Texts.CopyDetails, allowCloseDialog: false);
        var page = new TaskDialogPage
        {
            Caption = "ClipShelf",
            Heading = Texts.UnexpectedError,
            Text = Texts.UnexpectedErrorText,
            Icon = TaskDialogIcon.Error,
            Expander = new TaskDialogExpander(report.Details),
            Verification = new TaskDialogVerificationCheckBox(Texts.BlockingError),
            Buttons = { openIssue, copy, TaskDialogButton.Close },
        };
        if (_sender.IsAvailable)
            page.Buttons.Insert(1, send);

        send.Click += async (_, _) =>
        {
            send.Enabled = false;
            page.Text = Texts.SendingReport;
            page.Text = await TryAsync(() => _sender.SendAsync(report, GetFeedback()), Texts.ReportSent);
            send.Enabled = page.Text != Texts.ReportSent;
        };
        openIssue.Click += async (_, _) => page.Text = await TryAsync(() => Run(() => _desktop.OpenLink(GitHubIssue.CreateLink(report, GetFeedback()))), Texts.UnexpectedErrorText);
        copy.Click += async (_, _) => page.Text = await TryAsync(() => Run(() => _desktop.CopyText(report.Details)), Texts.DetailsCopied);

        ErrorFeedback GetFeedback() => new("", page.Verification.Checked);

        if (Application.OpenForms.OfType<MainForm>().FirstOrDefault() is { InvokeRequired: false } owner)
            TaskDialog.ShowDialog(owner, page);
        else
            TaskDialog.ShowDialog(page);
    }

    private static void KeepUpdatesOnThisThread()
    {
        if (SynchronizationContext.Current is null)
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
    }

    private static Task Run(Action action)
    {
        action();
        return Task.CompletedTask;
    }

    private static async Task<string> TryAsync(Func<Task> action, string successText)
    {
        try
        {
            await action();
            return successText;
        }
        catch (SortException ex)
        {
            return ex.Message;
        }
    }
}
