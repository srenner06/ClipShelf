namespace ClipShelf.UI;

public interface IFolderAccess
{
    Task<FolderAccessResult> AllowAsync();

    void Restart();
}
