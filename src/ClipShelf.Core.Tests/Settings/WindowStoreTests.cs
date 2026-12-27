using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Settings;

public sealed class WindowStoreTests : IDisposable
{
    private readonly TemporaryFolder _data = new();

    public void Dispose() => _data.Dispose();

    [Fact]
    public void Remembers_the_last_placement()
    {
        var folder = Path.Combine(_data.Path, "not", "created", "yet");
        var expected = new WindowPlacement(-1200, 40, 1100, 700, IsMaximized: true, Zoom: 125);

        Assert.Null(new WindowStore(folder).Load());
        new WindowStore(folder).TrySave(expected);

        Assert.Equal(expected, new WindowStore(folder).Load());
    }

    [Fact]
    public void Uses_the_normal_zoom_for_a_file_without_one()
    {
        File.WriteAllText(Path.Combine(_data.Path, "window.json"), """{"X":10,"Y":20,"Width":1100,"Height":700,"IsMaximized":false}""");

        Assert.Equal(new WindowPlacement(10, 20, 1100, 700, IsMaximized: false, Zoom: 100), new WindowStore(_data.Path).Load());
    }

    [Fact]
    public void Ignores_a_damaged_file()
    {
        File.WriteAllText(Path.Combine(_data.Path, "window.json"), "{ not json");

        Assert.Null(new WindowStore(_data.Path).Load());
    }
}
