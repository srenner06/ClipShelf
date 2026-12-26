using ClipShelf.Core;
using MudBlazor;

namespace ClipShelf.UI;

public sealed class ErrorNotifier
{
    private const string AccessKey = "folder-access";

    private readonly ISnackbar _snackbar;
    private readonly IFolderAccess _folderAccess;
    private readonly TransferQueue _transfers;

    public ErrorNotifier(ISnackbar snackbar, IFolderAccess folderAccess, TransferQueue transfers)
    {
        _snackbar = snackbar;
        _folderAccess = folderAccess;
        _transfers = transfers;
    }

    public void Show(SortException exception, string? key = null) => Show(exception.Message, exception.IsBlocked, false, key);

    public void Show(Transfer transfer) => Show(transfer.Error ?? "", transfer.IsBlocked, true, null);

    private void Show(string message, bool isBlocked, bool staysOpen, string? key)
    {
        if (!isBlocked)
        {
            _snackbar.Add(message, Severity.Error, options => options.RequireInteraction = staysOpen, key);
            return;
        }

        _snackbar.RemoveByKey(AccessKey);
        ShowWithButton(message, Severity.Error, "Allow ClipShelf", AllowAsync);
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
                ShowWithButton("ClipShelf is allowed now. Restart it to apply the change.", Severity.Success, "Restart now", RestartAsync);
                break;
            case FolderAccessResult.Cancelled:
                _snackbar.Add("Nothing was changed.", Severity.Info);
                break;
            default:
                _snackbar.Add(
                    "Windows didn't accept the change. Try it under Windows Security > Virus & threat protection > Manage ransomware protection.",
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
