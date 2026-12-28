namespace ClipShelf.Core.Files;

public sealed class RecycleBinRefusedException : IOException
{
    public RecycleBinRefusedException(string path, Exception? innerException = null)
        : base(Texts.RecycleBinRefused.With(Path.GetFileName(path)), innerException)
    {
    }
}
