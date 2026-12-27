using ClipShelf.Core.Clips;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Tests.Settings;

public sealed class SettingsValidatorTests
{
    private static ClipShelfSettings WithArchive(string? folder) =>
        new() { LibraryFolder = @"C:\OBS", UnusedClips = UnusedClips.Archive, ArchiveFolder = folder };

    [Fact]
    public void Accepts_the_defaults()
    {
        Assert.Null(SettingsValidator.GetFolderNameError(new ClipShelfSettings()));
        Assert.Null(SettingsValidator.GetUnusedFolderError(new ClipShelfSettings()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("a/b")]
    [InlineData("raw")]
    public void Rejects_unusable_folder_names(string name) =>
        Assert.NotNull(SettingsValidator.GetFolderNameError(new ClipShelfSettings { ProjectsFolderName = name }));

    [Theory]
    [InlineData("")]
    [InlineData("a/b")]
    [InlineData("raw")]
    [InlineData(" Projects ")]
    public void Checks_the_unused_folder_name_only_when_it_is_used(string name)
    {
        var settings = new ClipShelfSettings { UnusedFolderName = name };

        Assert.NotNull(SettingsValidator.GetUnusedFolderError(settings));
        Assert.Null(SettingsValidator.GetUnusedFolderError(settings with { UnusedClips = UnusedClips.RecycleBin }));
        Assert.Null(SettingsValidator.GetUnusedFolderError(settings with { UnusedClips = UnusedClips.Archive, ArchiveFolder = @"M:\Backup" }));
        Assert.Null(SettingsValidator.GetFolderNameError(settings));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(@"C:\OBS")]
    [InlineData(@"c:\obs\")]
    [InlineData(@"C:\OBS\Backup")]
    public void Rejects_unusable_folders_for_unused_clips(string? folder) =>
        Assert.NotNull(SettingsValidator.GetUnusedFolderError(WithArchive(folder)));

    [Theory]
    [InlineData(@"M:\Backup")]
    [InlineData(@"C:\OBS Backup")]
    [InlineData(@"C:\")]
    [InlineData(@"\\server\share\Backup")]
    public void Accepts_folders_outside_the_library(string folder) =>
        Assert.Null(SettingsValidator.GetUnusedFolderError(WithArchive(folder)));

    [Theory]
    [InlineData(@"C:\Games", false)]
    [InlineData(@"C:\Games\Sekiro", false)]
    [InlineData(@"D:\Archive\Old", false)]
    [InlineData(@"C:\", true)]
    [InlineData(@"C:\Videos", true)]
    public void Checks_recording_folders(string folder, bool isValid)
    {
        var settings = new ClipShelfSettings { LibraryFolder = @"C:\Games", ArchiveFolder = @"D:\Archive", RecordingFolders = new FolderList(folder) };

        Assert.Equal(isValid, SettingsValidator.GetRecordingFoldersError(settings) is null);
    }
}
