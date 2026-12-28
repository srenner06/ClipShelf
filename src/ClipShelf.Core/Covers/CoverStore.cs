using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;

namespace ClipShelf.Core.Covers;

public sealed class CoverStore
{
    public const string FileName = "cover";
    public const int MaxSizeInBytes = 20 * 1024 * 1024;

    public static string TooLargeMessage => Texts.PictureTooLarge.With(MaxSizeInBytes / 1024 / 1024);

    private static readonly string[] Extensions = [".jpg", ".jpeg", ".png", ".webp"];

    private readonly IRecycleBin _recycleBin;

    public CoverStore(IRecycleBin recycleBin)
    {
        _recycleBin = recycleBin;
    }

    public static ImageFile? Find(string folder) =>
        GetFiles(folder).Select(file => new ImageFile(file, File.GetLastWriteTimeUtc(file))).FirstOrDefault();

    public void Set(string folder, byte[] image, bool deletesPermanently)
    {
        if (image.Length > MaxSizeInBytes)
            throw new SortException(TooLargeMessage);

        var extension = GetExtension(image) ?? throw new SortException(Texts.NotAPicture);
        var picturePath = Path.Combine(folder, FileName + extension);
        var temporaryPath = picturePath + ".tmp";
        try
        {
            File.WriteAllBytes(temporaryPath, image);
            DeleteOld(folder, deletesPermanently);
            File.Move(temporaryPath, picturePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            FileMover.TryDelete(temporaryPath);
            throw FileError.ToSortException(Texts.PictureNotSaved, ex);
        }
    }

    public void Remove(string folder, bool isPermanent)
    {
        try
        {
            DeleteOld(folder, isPermanent);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(Texts.PictureNotRemoved, ex);
        }
    }

    private static IEnumerable<string> GetFiles(string folder) =>
        Extensions.Select(e => Path.Combine(folder, FileName + e)).Where(File.Exists);

    private static string? GetExtension(byte[] image)
    {
        if (image.AsSpan().StartsWith<byte>([0xFF, 0xD8, 0xFF]))
            return ".jpg";

        if (image.AsSpan().StartsWith<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            return ".png";

        return image.Length > 12 && image.AsSpan().StartsWith("RIFF"u8) && image.AsSpan(8).StartsWith("WEBP"u8) ? ".webp" : null;
    }

    private void DeleteOld(string folder, bool isPermanent)
    {
        foreach (var file in GetFiles(folder).ToList())
        {
            if (isPermanent)
                File.Delete(file);
            else
                _recycleBin.Recycle(file);
        }
    }
}
