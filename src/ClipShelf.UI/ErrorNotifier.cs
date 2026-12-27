using ClipShelf.Core.Clips;
using ClipShelf.Core.Errors;
using ClipShelf.Core.Files;
using ClipShelf.UI.Desktop;
using MudBlazor;

namespace ClipShelf.UI;

public sealed class ErrorNotifier
{
    private const string AccessKey = "folder-access";

    private readonly ISnackbar _snackbar;
    private readonly IFolderAccess _folderAccess;
    private readonly TransferQueue _transfers;
    private readonly ErrorLog _log;

    public ErrorNotifier(ISnackbar snackbar, IFolderAccess folderAccess, TransferQueue transfers, ErrorLog log)
    {
        _snackbar = snackbar;
        _folderAccess = folderAccess;
        _transfers = transfers;
        _log = log;
    }

    public void Show(SortException exception, string? key = null)
    {
        if (exception.InnerException is not null)
            _log.Write(exception);

        Show(exception.Message, exception.IsBlocked, false, key);
    }

    public void Show(Transfer transfer)
    {
        if (transfer.Exception is { } exception)
            _log.Write(exception);

        Show(transfer.Error ?? "", transfer.IsBlocked, true, null);
    }

    private void Show(string message, bool isBlocked, bool staysOpen, string? key)
    {
        if (!isBlocked)
        {
            _snackbar.Add(message, Severity.Error, options => options.RequireInteraction = staysOpen, key);
            return;
        }

        _snackbar.RemoveByKey(AccessKey);
        ShowWithButton(message, Severity.Error, Texts.AllowClipShelf, AllowAsync);
    }

    public bool Try(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (SortException ex)
        {
            Show(ex);
            return false;
        }
    }

    public async Task<bool> TryAsync(Func<Task> action)
    {
        try
        {
            await action();
            return true;
        }
        catch (SortException ex)
        {
            Show(ex);
            return false;
        }
    }

    public async Task AllowAsync()
    {
        switch (await _folderAccess.AllowAsync())
        {
            case FolderAccessResult.Allowed:
                ShowWithButton(Texts.Allowed, Severity.Success, Texts.RestartNow, RestartAsync);
                break;
            case FolderAccessResult.Cancelled:
                _snackbar.Add(Texts.NothingChanged, Severity.Info);
                break;
            default:
                _snackbar.Add(
                    Texts.AllowFailed,
                    Severity.Error,
                    options => options.RequireInteraction = true);
                break;
        }
    }

    private async Task RestartAsync()
    {
        await _transfers.StopAsync();
        _folderAccess.Restart();
    }

    private void ShowWithButton(string message, Severity severity, string button, Func<Task> onClick) =>
        _snackbar.Add(message, severity, options =>
        {
            options.RequireInteraction = true;
            options.Action = button;
            options.OnClick = _ => onClick();
        }, AccessKey);
}
