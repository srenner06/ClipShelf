using ClipShelf.Core.Clips;
using ClipShelf.Core.Covers;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Covers;

public sealed class CoverStoreTests : IDisposable
{
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 1];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];
    private static readonly byte[] Webp = "RIFF1234WEBPdata"u8.ToArray();

    private readonly TemporaryFolder _folder = new();
    private readonly TemporaryFolder _bin = new();
    private readonly FakeRecycleBin _recycleBin;
    private readonly CoverStore _covers;

    public CoverStoreTests()
    {
        _recycleBin = new FakeRecycleBin(_bin.Path);
        _covers = new CoverStore(_recycleBin);
    }

    private string? CoverName => Path.GetFileName(CoverStore.Find(_folder.Path)?.FullPath);

    public void Dispose()
    {
        _folder.Dispose();
        _bin.Dispose();
    }

    [Fact]
    public void Recognises_the_format_by_its_content()
    {
        Assert.Null(CoverName);

        _covers.Set(_folder.Path, Jpg, false);
        Assert.Equal("cover.jpg", CoverName);

        _covers.Set(_folder.Path, Png, false);
        Assert.Equal("cover.png", CoverName);

        _covers.Set(_folder.Path, Webp, false);
        Assert.Equal("cover.webp", CoverName);
    }

    [Fact]
    public void Moves_replaced_and_removed_pictures_to_the_recycle_bin()
    {
        _covers.Set(_folder.Path, Jpg, false);
        _covers.Set(_folder.Path, Png, false);
        Assert.True(File.Exists(Path.Combine(_bin.Path, "cover.jpg")));

        _covers.Remove(_folder.Path, false);
        Assert.Null(CoverName);
        Assert.True(File.Exists(Path.Combine(_bin.Path, "cover.png")));
    }

    [Fact]
    public void Rejects_other_files()
    {
        _covers.Set(_folder.Path, Jpg, false);

        Assert.Throws<SortException>(() => _covers.Set(_folder.Path, "<svg/>"u8.ToArray(), false));
        Assert.Throws<SortException>(() => _covers.Set(_folder.Path, [], false));

        Assert.Equal("cover.jpg", CoverName);
    }

    [Fact]
    public void Keeps_the_old_picture_when_replacing_fails()
    {
        _covers.Set(_folder.Path, Jpg, false);
        _recycleBin.Fails = true;

        Assert.Throws<SortException>(() => _covers.Set(_folder.Path, Png, false));

        Assert.Equal("cover.jpg", Path.GetFileName(Assert.Single(Directory.GetFiles(_folder.Path))));
    }
}
