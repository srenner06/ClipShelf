namespace ClipShelf.Core.Files;

public interface IRecycleBin
{
    string Recycle(string path);

    void Restore(string recycledPath, string originalPath);
}
