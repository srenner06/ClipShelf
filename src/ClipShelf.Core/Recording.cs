namespace ClipShelf.Core;

public sealed record Recording(string FullPath, string Game, DateTime RecordedAt, long SizeInBytes)
{
    public bool HasGame => Game.Length > 0;

    public string FileName => Path.GetFileName(FullPath);
}
