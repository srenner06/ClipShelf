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
        var expected = new WindowPlacement(-1200, 40, 1100, 700, IsMaximized: true);

        Assert.Null(new WindowStore(folder).Load());
        new WindowStore(folder).TrySave(expected);

        Assert.Equal(expected, new WindowStore(folder).Load());
    }

    [Fact]
    public void Ignores_a_damaged_file()
    {
        File.WriteAllText(Path.Combine(_data.Path, "window.json"), "{ not json");

        Assert.Null(new WindowStore(_data.Path).Load());
    }
}
