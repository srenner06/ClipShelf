using ClipShelf.Core.Settings;

namespace ClipShelf.UI.Development;

internal sealed class ScenarioRunner
{
    private readonly IAppLauncher _launcher;

    public ScenarioRunner(IAppLauncher launcher)
    {
        _launcher = launcher;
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

    private static void Prepare(Scenario scenario, string dataFolder)
    {
        var libraryFolder = Path.Combine(dataFolder, "Recordings");
        var settings = new ClipShelfSettings { LibraryFolder = libraryFolder, Language = AppLanguage.Current };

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
                SampleLibrary.Create(settings);
                new SettingsStore(dataFolder).Save(settings);
                break;
            case Scenario.MissingFolders:
                new SettingsStore(dataFolder).Save(settings with { ArchiveFolder = Path.Combine(dataFolder, "Archive") });
                break;
        }
    }
}
