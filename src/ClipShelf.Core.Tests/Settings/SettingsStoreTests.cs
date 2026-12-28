using ClipShelf.Core.Clips;
using ClipShelf.Core.Library;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Settings;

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
        Assert.Equal(AppTheme.System, settings.Theme);
    }

    [Fact]
    public void Stays_dark_with_settings_from_before_there_were_themes()
    {
        File.WriteAllText(Path.Combine(_data.Path, "settings.json"), """{ "InboxFolderName": "Raw" }""");

        Assert.Equal(AppTheme.Dark, new SettingsStore(_data.Path).Load().Theme);
    }

    [Fact]
    public void Reads_the_recycle_bin_for_unused_clips_from_before_there_was_a_choice()
    {
        File.WriteAllText(Path.Combine(_data.Path, "settings.json"), """{ "UnusedClips": "RecycleBin" }""");

        var settings = new SettingsStore(_data.Path).Load();

        Assert.Equal(UnusedClips.Delete, settings.UnusedClips);
        Assert.False(settings.DeletesPermanently);
    }

    [Fact]
    public void Saves_and_overwrites_settings()
    {
        var folder = Path.Combine(_data.Path, "not", "created", "yet");
        var expected = new ClipShelfSettings { LibraryFolder = @"C:\Vidéos\OBS", RecordingFolders = new FolderList(@"D:\Radeon ReLive", @"E:\"), InboxFolderName = "New", UnusedClips = UnusedClips.Archive, ArchiveFolder = @"M:\Backup", VideoEditorPath = @"D:\Editor\Editor.exe", LibrarySort = LibrarySort.Name, Theme = AppTheme.Light };

        new SettingsStore(folder).Save(new ClipShelfSettings { LibraryFolder = "old" });
        new SettingsStore(folder).Save(expected);

        Assert.Equal(expected, new SettingsStore(folder).Load());
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("""{ "InboxFolderName": null }""")]
    [InlineData("""{ "UnusedClips": "Unknown" }""")]
    public void Keeps_a_copy_of_damaged_settings(string json)
    {
        File.WriteAllText(Path.Combine(_data.Path, "settings.json"), json);
        var store = new SettingsStore(_data.Path);

        Assert.Equal(ClipShelfSettings.FirstStart, store.Load());
        Assert.Equal(json, File.ReadAllText(store.DamagedCopyPath!));

        store.Save(new ClipShelfSettings());
        Assert.Null(store.DamagedCopyPath);
    }

    [Fact]
    public void Has_no_damaged_copy_on_the_first_start()
    {
        var store = new SettingsStore(_data.Path);

        Assert.Equal(ClipShelfSettings.FirstStart, store.Load());
        Assert.Null(store.DamagedCopyPath);
    }

    [Fact]
    public void Keeps_settings_of_other_versions()
    {
        var path = Path.Combine(_data.Path, "settings.json");
        File.WriteAllText(path, """{ "LibraryFolder": "D:\\Clips", "LibrarySort": 1, "FromLater": 5 }""");
        var store = new SettingsStore(_data.Path);

        store.Save(store.Load() with { InboxFolderName = "New" });

        Assert.Contains("\"FromLater\": 5", File.ReadAllText(path));
        Assert.Contains("\"LibrarySort\": \"Name\"", File.ReadAllText(path));
        Assert.Equal((@"D:\Clips", "New"), (store.Load().LibraryFolder, store.Load().InboxFolderName));
    }

    [Theory]
    [InlineData(UnusedClips.GameFolder, "Old clips")]
    [InlineData(UnusedClips.Delete, "Unused")]
    public void Normalizing_trims_names_and_ignores_an_unused_one(UnusedClips unusedClips, string expected)
    {
        var settings = new ClipShelfSettings { InboxFolderName = " New ", UnusedFolderName = " Old clips ", UnusedClips = unusedClips };

        var normalized = settings.Normalize(new ClipShelfSettings());

        Assert.Equal(("New", expected), (normalized.InboxFolderName, normalized.UnusedFolderName));
    }
}
