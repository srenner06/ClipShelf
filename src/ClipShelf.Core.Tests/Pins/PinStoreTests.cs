using ClipShelf.Core.Clips;
using ClipShelf.Core.Pins;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Pins;

public sealed class PinStoreTests : IDisposable
{
    private const string Game = @"D:\Clips\Inari";
    private const string Project = @"D:\Clips\Inari\Projects\Kanae";

    private readonly TemporaryFolder _data = new();

    public void Dispose() => _data.Dispose();

    [Fact]
    public void Remembers_pins()
    {
        var folder = Path.Combine(_data.Path, "not", "created", "yet");
        var pins = new PinStore(folder);
        pins.SetPinned(Game, true);
        pins.SetPinned(Project, true);
        pins.SetPinned(Game, false);

        var reloaded = new PinStore(folder);

        Assert.False(reloaded.IsPinned(Game));
        Assert.True(reloaded.IsPinned(Project));
        Assert.True(reloaded.IsPinned(Project.ToUpperInvariant()));
    }

    [Fact]
    public void Follows_a_renamed_folder()
    {
        const string NewProject = @"D:\Clips\Inari\Projects\Kanae 2";
        var pins = new PinStore(_data.Path);
        pins.SetPinned(Project, true);

        pins.ChangeFolder(Project, NewProject);
        pins.ChangeFolder(Game, @"D:\Clips\Other");

        var reloaded = new PinStore(_data.Path);
        Assert.False(reloaded.IsPinned(Project));
        Assert.True(reloaded.IsPinned(NewProject));
        Assert.False(reloaded.IsPinned(@"D:\Clips\Other"));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{ "Folders": null }""")]
    [InlineData("""{ "Folders": [null] }""")]
    public void Starts_without_pins_when_the_file_is_damaged(string content)
    {
        File.WriteAllText(Path.Combine(_data.Path, "pins.json"), content);

        var pins = new PinStore(_data.Path);
        Assert.False(pins.IsPinned(Game));

        pins.SetPinned(Game, true);
        Assert.True(new PinStore(_data.Path).IsPinned(Game));
    }

    [Fact]
    public void Keeps_the_old_pins_when_saving_fails()
    {
        var pins = new PinStore(_data.Path);
        Directory.CreateDirectory(Path.Combine(_data.Path, "pins.json"));

        Assert.Throws<SortException>(() => pins.SetPinned(Game, true));
        Assert.False(pins.IsPinned(Game));
    }
}
