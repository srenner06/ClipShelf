using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly TemporaryFolder _data = new();

    public void Dispose() => _data.Dispose();

    [Fact]
    public void Starts_with_defaults()
    {
        var settings = new SettingsStore(_data.Path).Load();

        Assert.Null(settings.LibraryFolder);
        Assert.Equal("Raw", settings.InboxFolderName);
    }

    [Fact]
    public void Saves_and_overwrites_settings()
    {
        var folder = Path.Combine(_data.Path, "not", "created", "yet");
        var expected = new ClipShelfSettings { LibraryFolder = @"C:\Vidéos\OBS", InboxFolderName = "New", UnusedClips = UnusedClips.OtherFolder, OtherUnusedFolder = @"M:\Backup", VideoEditorPath = @"D:\Editor\Editor.exe", LibrarySort = LibrarySort.Name };

        new SettingsStore(folder).Save(new ClipShelfSettings { LibraryFolder = "old" });
        new SettingsStore(folder).Save(expected);

        Assert.Equal(expected, new SettingsStore(folder).Load());
    }

    [Fact]
    public void Falls_back_to_defaults_when_the_file_is_damaged()
    {
        File.WriteAllText(Path.Combine(_data.Path, "settings.json"), "{ not json");

        Assert.Equal(new ClipShelfSettings(), new SettingsStore(_data.Path).Load());
    }
}
