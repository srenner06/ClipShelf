using ClipShelf.Core.Errors;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Errors;

public sealed class ErrorLogTests : IDisposable
{
    private readonly TemporaryFolder _data = new();
    private readonly ErrorLog _log;

    public ErrorLogTests() => _log = new ErrorLog(Path.Combine(_data.Path, "data"), "1.3.0");

    public void Dispose() => _data.Dispose();

    [Fact]
    public void Saves_every_error_with_its_cause_and_version()
    {
        Assert.False(_log.HasEntries);

        var first = _log.Write(new InvalidOperationException("First", new IOException("Disk is full")));
        var second = _log.Write(new InvalidOperationException("Second"));

        Assert.True(_log.HasEntries);
        Assert.Contains("ClipShelf 1.3.0", first.Details);
        Assert.Contains("Disk is full", first.Details);
        var content = File.ReadAllText(_log.FilePath);
        Assert.True(content.IndexOf(first.Details, StringComparison.Ordinal) < content.IndexOf(second.Details, StringComparison.Ordinal));
    }

    [Fact]
    public void Leaves_out_the_name_of_the_user_folder()
    {
        var userFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        var report = _log.Write(new IOException($@"Cannot open {userFolder.ToUpperInvariant()}\Videos\clip.mp4"));

        Assert.Contains(@"%USERPROFILE%\Videos\clip.mp4", report.Details);
        Assert.Equal(@"IOException: Cannot open %USERPROFILE%\Videos\clip.mp4", report.Title);
        Assert.DoesNotContain(userFolder, File.ReadAllText(_log.FilePath), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Starts_a_new_file_when_the_old_one_is_large()
    {
        _data.AddFile(@"data\errors.log", (int)ErrorLog.MaxSizeInBytes + 1);

        var report = _log.Write(new InvalidOperationException("New"));

        Assert.StartsWith(report.Details, File.ReadAllText(_log.FilePath));
        Assert.Equal(ErrorLog.MaxSizeInBytes + 1, new FileInfo(Path.Combine(_data.Path, "data", "errors.old.log")).Length);
    }

    [Fact]
    public void Still_describes_the_error_when_the_file_is_locked()
    {
        var path = _data.AddFile(@"data\errors.log");
        using var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);

        Assert.Contains("Locked out", _log.Write(new InvalidOperationException("Locked out")).Details);
    }
}
