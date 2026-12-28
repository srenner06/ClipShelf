using ClipShelf.Core.Files;

namespace ClipShelf.Core.Tests.Helpers;

public sealed class FakeRecycleBin : IRecycleBin
{
    private readonly string _folder;

    public FakeRecycleBin(string folder)
    {
        _folder = folder;
    }

    public bool Fails { get; set; }

    public string? RefusedExtension { get; set; }

    public string Recycle(string path)
    {
        if (Fails)
            throw new IOException("Recycle Bin unavailable");

        if (Path.GetExtension(path) == RefusedExtension)
            throw new RecycleBinRefusedException(path);

        Directory.CreateDirectory(_folder);
        var target = Path.Combine(_folder, Path.GetFileName(path));
        Directory.Move(path, target);
        return target;
    }

    public void Restore(string recycledPath, string originalPath) => File.Move(recycledPath, originalPath);
}
