using ClipShelf.Core.Clips;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Clips;

public sealed class InboxScannerTests : IDisposable
{
    private readonly TemporaryFolder _library = new();

    public void Dispose() => _library.Dispose();

    private IReadOnlyList<Recording> Scan(string inbox = "Raw") => InboxScanner.ScanLibrary(_library.Path, inbox, "Projects");

    [Fact]
    public void Finds_recordings_of_every_game_newest_first()
    {
        var older = _library.AddFile("Elden Ring/Raw/2026-09-13 18-59-43.mp4", size: 5);
        var newer = _library.AddFile("Sekiro/Raw/2026-12-26 00-58-25.mkv", size: 7);

        Assert.Equal(
            [
                new Recording(newer, "Sekiro", new DateTime(2026, 12, 26, 0, 58, 25), 7),
                new Recording(older, "Elden Ring", new DateTime(2026, 9, 13, 18, 59, 43), 5),
            ],
            Scan());
    }

    [Fact]
    public void Finds_recordings_next_to_the_inbox_and_without_a_game()
    {
        var withoutGame = _library.AddFile("2026-01-03 10-00-00.mp4", size: 3);
        var inGame = _library.AddFile("Sekiro/2026-01-02 10-00-00.mp4", size: 2);
        var inInbox = _library.AddFile("Sekiro/Raw/2026-01-01 10-00-00.mp4", size: 1);

        Assert.Equal(
            [
                new Recording(withoutGame, "", new DateTime(2026, 1, 3, 10, 0, 0), 3),
                new Recording(inGame, "Sekiro", new DateTime(2026, 1, 2, 10, 0, 0), 2),
                new Recording(inInbox, "Sekiro", new DateTime(2026, 1, 1, 10, 0, 0), 1),
            ],
            Scan());
    }

    [Fact]
    public void Ignores_files_in_other_folders()
    {
        _library.AddFile("Sekiro/Finished/Genichiro.mov");
        _library.AddFile("Sekiro/Videos/Genichiro/Footage/2026-01-01 10-00-00.mp4");

        Assert.Empty(Scan());
    }

    [Fact]
    public void Ignores_files_that_are_not_videos()
    {
        _library.AddFile("Sekiro/Raw/Screenshot 2026-01-01 10-00-00.png");
        _library.AddFile("Sekiro/Raw/notes.txt");

        Assert.Empty(Scan());
    }

    [Fact]
    public void Finds_recordings_in_subfolders_and_with_uppercase_extensions()
    {
        _library.AddFile("Sekiro/Raw/2026-01/2026-01-01 10-00-00.MP4");

        Assert.Equal("Sekiro", Assert.Single(Scan()).Game);
    }

    [Fact]
    public void Reads_the_date_after_a_prefix()
    {
        _library.AddFile("Sekiro/Raw/Replay 2026-01-02 10-20-30.mp4");

        Assert.Equal(new DateTime(2026, 1, 2, 10, 20, 30), Assert.Single(Scan()).RecordedAt);
    }

    [Theory]
    [InlineData("Boss.mp4")]
    [InlineData("2026-99-99 10-00-00.mp4")]
    public void Uses_the_file_date_when_the_name_has_no_valid_date(string name)
    {
        var date = new DateTime(2025, 3, 4, 5, 6, 7);
        File.SetLastWriteTime(_library.AddFile($"Sekiro/Raw/{name}"), date);

        Assert.Equal(date, Assert.Single(Scan()).RecordedAt);
    }

    [Fact]
    public void Uses_the_configured_inbox_name()
    {
        _library.AddFile("Sekiro/Raw/a.mp4");
        var expected = _library.AddFile("Sekiro/New/b.mp4");

        Assert.Equal(expected, Assert.Single(Scan("New")).FullPath);
    }

    [Fact]
    public void Reports_a_missing_library_folder()
    {
        Assert.Throws<DirectoryNotFoundException>(() => InboxScanner.ScanLibrary(Path.Combine(_library.Path, "missing"), "Raw", "Projects"));
    }
}
