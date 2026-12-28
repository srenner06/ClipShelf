using ClipShelf.Core;
using ClipShelf.Core.Clips;
using ClipShelf.UI.Components.Deletion;
using MudBlazor;

namespace ClipShelf.UI.Deletion;

public sealed class DeletionPrompt
{
    private readonly IDialogService _dialogs;
    private readonly ErrorNotifier _errors;

    public DeletionPrompt(IDialogService dialogs, ErrorNotifier errors)
    {
        _dialogs = dialogs;
        _errors = errors;
    }

    public async Task<bool> AskAsync(string title, string text, bool isPermanent, IReadOnlyList<string>? contents = null)
    {
        var parameters = new DialogParameters<DeleteDialog>
        {
            { d => d.Text, text },
            { d => d.Contents, contents ?? [] },
            { d => d.IsPermanent, isPermanent },
        };
        var dialog = await _dialogs.ShowAsync<DeleteDialog>(title, parameters, new DialogOptions { MaxWidth = MaxWidth.ExtraSmall, FullWidth = true });
        return await dialog.Result is { Canceled: false };
    }

    public Task<bool> AskWithoutRecycleBinAsync(string name) => AskAsync(Texts.DeletePermanentlyInstead, Texts.NoRecycleBin.With(name), isPermanent: true);

    public async Task<bool> DeleteAsync(string name, bool isPermanent, Action<bool> delete)
    {
        try
        {
            await Task.Run(() => delete(isPermanent));
            return true;
        }
        catch (SortException ex) when (!ex.HasNoRecycleBin || isPermanent)
        {
            _errors.Show(ex);
            return false;
        }
        catch (SortException)
        {
            return await AskWithoutRecycleBinAsync(name) && await DeleteAsync(name, isPermanent: true, delete);
        }
    }
}
