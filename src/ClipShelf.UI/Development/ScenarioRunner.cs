using ClipShelf.Core.Settings;
using ClipShelf.UI.Appearance;

namespace ClipShelf.UI.Development;

internal sealed class ScenarioRunner
{
    private readonly IAppLauncher _launcher;
    private readonly ThemeState _theme;

    public ScenarioRunner(IAppLauncher launcher, ThemeState theme)
    {
        _launcher = launcher;
        _theme = theme;
    }

    public async Task RunAsync(Scenario scenario)
    {
        var dataFolder = Directory.CreateTempSubdirectory("clipshelf-dev-").FullName;
        Prepare(scenario, dataFolder);
        await _launcher.RunAsync(dataFolder);

        try
        {
            Directory.Delete(dataFolder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private void Prepare(Scenario scenario, string dataFolder)
    {
        var libraryFolder = Path.Combine(dataFolder, "Recordings");
        var recordingFolder = Path.Combine(dataFolder, "Radeon ReLive");
        var settings = new ClipShelfSettings { LibraryFolder = libraryFolder, Language = AppLanguage.Current, Theme = _theme.Theme };

        switch (scenario)
        {
            case Scenario.DamagedSettings:
                File.WriteAllText(Path.Combine(dataFolder, "settings.json"), "{ damaged");
                break;
            case Scenario.EmptyLibrary:
                Directory.CreateDirectory(libraryFolder);
                new SettingsStore(dataFolder).Save(settings);
                break;
            case Scenario.SampleLibrary:
                SampleLibrary.Create(settings, recordingFolder);
                new SettingsStore(dataFolder).Save(settings with { RecordingFolders = new FolderList(recordingFolder) });
                break;
            case Scenario.MissingFolders:
                new SettingsStore(dataFolder).Save(settings with { ArchiveFolder = Path.Combine(dataFolder, "Archive"), RecordingFolders = new FolderList(recordingFolder) });
                break;
        }
    }
}
