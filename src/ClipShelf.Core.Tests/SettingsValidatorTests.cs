namespace ClipShelf.Core.Tests;

public sealed class SettingsValidatorTests
{
    private static ClipShelfSettings WithOtherFolder(string? folder) =>
        new() { LibraryFolder = @"C:\OBS", UnusedClips = UnusedClips.OtherFolder, OtherUnusedFolder = folder };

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
    [InlineData(null)]
    [InlineData(@"C:\OBS")]
    [InlineData(@"c:\obs\")]
    [InlineData(@"C:\OBS\Backup")]
    public void Rejects_unusable_folders_for_unused_clips(string? folder) =>
        Assert.NotNull(SettingsValidator.GetUnusedFolderError(WithOtherFolder(folder)));

    [Theory]
    [InlineData(@"M:\Backup")]
    [InlineData(@"C:\OBS Backup")]
    [InlineData(@"C:\")]
    [InlineData(@"\\server\share\Backup")]
    public void Accepts_folders_outside_the_library(string folder) =>
        Assert.Null(SettingsValidator.GetUnusedFolderError(WithOtherFolder(folder)));
}
