using ClipShelf.Core.Files;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Files;

public sealed class FolderCheckTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Leaves_nothing_behind_in_a_writable_folder()
    {
        Assert.True(FolderCheck.CanWrite(_folder.Path));

        Assert.Empty(Directory.GetFileSystemEntries(_folder.Path));
    }

    [Fact]
    public void Reports_a_folder_that_cannot_be_written_to() =>
        Assert.False(FolderCheck.CanWrite(Path.Combine(_folder.Path, "missing")));
}
