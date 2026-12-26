using System.Text.Json;

namespace ClipShelf.Core;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _dataFolder;
    private readonly string _settingsPath;

    public SettingsStore(string dataFolder)
    {
        _dataFolder = dataFolder;
        _settingsPath = Path.Combine(dataFolder, "settings.json");
    }

    public ClipShelfSettings Load()
    {
        if (!File.Exists(_settingsPath))
            return new ClipShelfSettings();

        try
        {
            return JsonSerializer.Deserialize<ClipShelfSettings>(File.ReadAllText(_settingsPath)) ?? new ClipShelfSettings();
        }
        catch (JsonException)
        {
            return new ClipShelfSettings();
        }
    }

    public void Save(ClipShelfSettings settings)
    {
        Directory.CreateDirectory(_dataFolder);

        var temporaryPath = _settingsPath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings, JsonOptions));
        File.Move(temporaryPath, _settingsPath, overwrite: true);
    }
}
