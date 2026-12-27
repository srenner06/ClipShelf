using ClipShelf.Core.Clips;
using ClipShelf.Core.Moments;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Moments;

public sealed class MomentStoreTests : IDisposable
{
    private const string Clip = "2026-01-01 10-00-00.mp4";

    private readonly TemporaryFolder _game = new();

    public void Dispose() => _game.Dispose();

    private IReadOnlyList<Moment> Moments => MomentStore.Load(_game.Path, Clip);

    private static Moment At(int seconds, string text = "") => new(TimeSpan.FromSeconds(seconds), text);

    [Fact]
    public void Keeps_moments_in_order_and_per_clip()
    {
        MomentStore.Add(_game.Path, Clip, At(751, " good part "));
        MomentStore.Add(_game.Path, Clip, At(30, "Größe ✓"));
        MomentStore.Add(_game.Path, "other.mp4", At(5));

        Assert.Equal([At(30, "Größe ✓"), At(751, "good part")], Moments);
        Assert.Contains("\"00:12:31\"", File.ReadAllText(Path.Combine(_game.Path, MomentStore.FileName)));
    }

    [Fact]
    public void Replaces_a_moment_at_the_same_time()
    {
        MomentStore.Add(_game.Path, Clip, At(30, "old"));
        MomentStore.Add(_game.Path, Clip, At(30, "new"));

        Assert.Equal([At(30, "new")], Moments);
    }

    [Fact]
    public void Removes_a_moment()
    {
        MomentStore.Add(_game.Path, Clip, At(30));
        MomentStore.Remove(_game.Path, Clip, At(30));

        Assert.Empty(Moments);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("""{"Clips":{"a.mp4":[null]}}""")]
    [InlineData("""{"Clips":{"a.mp4":null}}""")]
    [InlineData("""{"Version":99}""")]
    public void Never_overwrites_a_file_it_cannot_read(string content)
    {
        var file = Path.Combine(_game.Path, MomentStore.FileName);
        File.WriteAllText(file, content);

        Assert.Throws<SortException>(() => Moments);
        Assert.Throws<SortException>(() => MomentStore.Add(_game.Path, Clip, At(30)));
        Assert.Equal(content, File.ReadAllText(file));
    }
}
