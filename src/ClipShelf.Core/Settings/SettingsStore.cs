using System.Text.Json;

namespace ClipShelf.Core.Settings;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, RespectNullableAnnotations = true };

    private readonly Lock _fileLock = new();
    private readonly string _dataFolder;
    private readonly string _settingsPath;
    private readonly string _damagedPath;

    public SettingsStore(string dataFolder)
    {
        _dataFolder = dataFolder;
        _settingsPath = Path.Combine(dataFolder, "settings.json");
        _damagedPath = Path.Combine(dataFolder, "settings.damaged.json");
    }

    public string? DamagedCopyPath => !File.Exists(_settingsPath) && File.Exists(_damagedPath) ? _damagedPath : null;

    public ClipShelfSettings Load()
    {
        lock (_fileLock)
        {
            if (!File.Exists(_settingsPath))
                return ClipShelfSettings.FirstStart;

            try
            {
                if (JsonSerializer.Deserialize<ClipShelfSettings>(File.ReadAllText(_settingsPath), JsonOptions) is { } settings)
                    return settings;
            }
            catch (JsonException)
            {
            }

            File.Move(_settingsPath, _damagedPath, overwrite: true);
            return ClipShelfSettings.FirstStart;
        }
    }

    public void Save(ClipShelfSettings settings)
    {
        lock (_fileLock)
        {
            Directory.CreateDirectory(_dataFolder);

            var temporaryPath = _settingsPath + ".tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(temporaryPath, _settingsPath, overwrite: true);
        }
    }
}
