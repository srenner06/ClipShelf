namespace ClipShelf.Core;

public sealed record ArchivedClip(string FullPath, long? SizeInBytes)
{
    public string FileName => Path.GetFileName(FullPath);

    public bool IsAvailable => SizeInBytes is not null;
}
