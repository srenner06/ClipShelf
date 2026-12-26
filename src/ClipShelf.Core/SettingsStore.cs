using System.Text.Json;

namespace ClipShelf.Core;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _dataFolder;
    private readonly string _file;

    public SettingsStore(string dataFolder)
    {
        _dataFolder = dataFolder;
        _file = Path.Combine(dataFolder, "settings.json");
    }

    public ClipShelfSettings Load()
    {
        if (!File.Exists(_file))
            return new ClipShelfSettings();

        try
        {
            return JsonSerializer.Deserialize<ClipShelfSettings>(File.ReadAllText(_file)) ?? new ClipShelfSettings();
        }
        catch (JsonException)
        {
            return new ClipShelfSettings();
        }
    }

    public void Save(ClipShelfSettings settings)
    {
        Directory.CreateDirectory(_dataFolder);

        var temporary = _file + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings, JsonOptions));
        File.Move(temporary, _file, overwrite: true);
    }
}
