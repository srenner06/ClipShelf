namespace ClipShelf.Core;

public interface IRecycleBin
{
    string Recycle(string path);

    void Restore(string recycledPath, string originalPath);
}
