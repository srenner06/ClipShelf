namespace ClipShelf.UI.Desktop;

public interface IFolderAccess
{
    Task<FolderAccessResult> AllowAsync();

    void Restart();
}
