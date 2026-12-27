using ClipShelf.Core.Files;

namespace ClipShelf.Core.Tests.Files;

public sealed class FileErrorTests
{
    [Fact]
    public void Explains_changes_that_windows_blocks()
    {
        Assert.Contains("ransomware protection", FileError.Describe(new FileNotFoundException()), StringComparison.Ordinal);
        Assert.Contains("ransomware protection", FileError.Describe(new UnauthorizedAccessException()), StringComparison.Ordinal);
    }

    [Fact]
    public void Marks_only_blocked_changes()
    {
        Assert.True(FileError.ToSortException("Failed", new UnauthorizedAccessException()).IsBlocked);
        Assert.False(FileError.ToSortException("Failed", new IOException()).IsBlocked);
    }

    [Fact]
    public void Keeps_other_messages() => Assert.Equal("Disk full", FileError.Describe(new IOException("Disk full")));
}
