using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;

namespace ClipShelf.Core.Settings;

public sealed class WindowStore
{
    private readonly string _dataFolder;
    private readonly string _windowPath;

    public WindowStore(string dataFolder)
    {
        _dataFolder = dataFolder;
        _windowPath = Path.Combine(dataFolder, "window.json");
    }

    public WindowPlacement? Load()
    {
        try
        {
            return JsonFile.Load<WindowPlacement>(_windowPath);
        }
        catch (SortException)
        {
            return null;
        }
    }

    public void TrySave(WindowPlacement placement)
    {
        try
        {
            Directory.CreateDirectory(_dataFolder);
            JsonFile.Save(_windowPath, placement, Texts.WindowNotSaved);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SortException)
        {
        }
    }
}
