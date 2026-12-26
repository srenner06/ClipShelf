namespace ClipShelf.Core;

public sealed record Recording(string FullPath, string Game, DateTime RecordedAt, long SizeInBytes)
{
    public string FileName => Path.GetFileName(FullPath);
}
