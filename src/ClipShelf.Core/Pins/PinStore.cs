using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;

namespace ClipShelf.Core.Pins;

public sealed class PinStore
{
    private readonly string _dataFolder;
    private readonly string _pinsPath;
    private HashSet<string> _folders;

    public PinStore(string dataFolder)
    {
        _dataFolder = dataFolder;
        _pinsPath = Path.Combine(dataFolder, "pins.json");
        _folders = ToSet(Load(_pinsPath));
    }

    public event Action? Changed;

    public IReadOnlyList<string> Folders => _folders.ToArray();

    public bool IsPinned(string folder) => _folders.Contains(folder);

    public void SetPinned(string folder, bool isPinned)
    {
        var folders = ToSet(_folders);
        if (isPinned ? folders.Add(folder) : folders.Remove(folder))
            Save(folders);
    }

    public void ChangeFolder(string oldFolder, string newFolder)
    {
        var folders = ToSet(_folders);
        if (!folders.Remove(oldFolder))
            return;

        folders.Add(newFolder);
        Save(folders);
    }

    private static HashSet<string> ToSet(IEnumerable<string> folders) => new(folders, StringComparer.OrdinalIgnoreCase);

    private static IEnumerable<string> Load(string path)
    {
        try
        {
            return JsonFile.Load<PinData>(path)?.Folders.Where(f => f is not null) ?? [];
        }
        catch (SortException)
        {
            return [];
        }
    }

    private void Save(HashSet<string> folders)
    {
        try
        {
            Directory.CreateDirectory(_dataFolder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(Texts.PinNotSaved, ex);
        }

        JsonFile.Save(_pinsPath, new PinData { Folders = folders.Order(StringComparer.OrdinalIgnoreCase).ToArray() }, Texts.PinNotSaved);
        _folders = folders;
        Changed?.Invoke();
    }
}
