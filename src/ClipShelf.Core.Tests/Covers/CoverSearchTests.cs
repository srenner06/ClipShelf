using ClipShelf.Core.Clips;
using ClipShelf.Core.Covers;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Covers;

public sealed class CoverSearchTests : IDisposable
{
    private const string ImageFolder = "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/";

    private readonly FakeWeb _web = new();
    private readonly HttpClient _client;
    private readonly CoverSearch _search;

    public CoverSearchTests()
    {
        _client = new HttpClient(_web);
        _search = new CoverSearch(_client);
    }

    public void Dispose() => _client.Dispose();

    private Task<IReadOnlyList<GameCover>> SearchAsync(string name = "Hollow Knight") => _search.SearchAsync(name, TestContext.Current.CancellationToken);

    private void AddResults(string games)
    {
        _web.TextsByUrlPart["/storesearch/"] = """{"total":3,"items":[{"type":"app","name":"A","id":2},{"type":"app","name":"B","id":1},{"type":"app","name":"C","id":3}]}""";
        _web.TextsByUrlPart["/GetItems/"] = $$$"""{"response":{"store_items":[{{{games}}}]}}""";
    }

    private static string Game(int id, string name, int type = 0, string assets = "\"library_capsule\":\"x/small.jpg\",\"library_capsule_2x\":\"x/large.jpg\"") =>
        $$$"""{"appid":{{{id}}},"name":"{{{name}}}","type":{{{type}}},"assets":{"asset_url_format":"steam/apps/{{{id}}}/${FILENAME}?t=5",{{{assets}}}}}""";

    [Fact]
    public async Task Finds_covers_in_the_order_of_the_search()
    {
        AddResults(string.Join(",", Game(1, "Silksong"), Game(2, "Hollow Knight")));

        var covers = await SearchAsync(" Hollow Knight & more ");

        Assert.Equal(["Hollow Knight", "Silksong"], covers.Select(c => c.GameName));
        Assert.Equal(new Uri(ImageFolder + "2/x/small.jpg?t=5"), covers[0].PreviewUri);
        Assert.Equal(new Uri(ImageFolder + "2/x/large.jpg?t=5"), covers[0].ImageUri);
        Assert.Contains("term=Hollow%20Knight%20%26%20more&", _web.RequestedUrls.First());
    }

    [Fact]
    public async Task Leaves_out_soundtracks_and_games_without_a_cover()
    {
        AddResults(string.Join(",", Game(1, "Soundtrack", type: 11), Game(2, "No cover", assets: "\"header\":\"h.jpg\""), Game(3, "Small only", assets: "\"library_capsule\":\"s.jpg\"")));

        var cover = Assert.Single(await SearchAsync());

        Assert.Equal("Small only", cover.GameName);
        Assert.Equal(cover.PreviewUri, cover.ImageUri);
    }

    [Fact]
    public async Task Ignores_pictures_from_an_unexpected_place()
    {
        AddResults(Game(1, "Odd", assets: "\"library_capsule\":\"../../../../other.jpg\""));

        Assert.Empty(await SearchAsync());
    }

    [Fact]
    public async Task Offers_an_older_cover_when_it_differs()
    {
        AddResults(string.Join(",", Game(1, "Changed"), Game(2, "Same"), Game(3, "Never moved", assets: "\"library_capsule\":\"library_600x900.jpg\"")));
        foreach (var id in new[] { 1, 2 })
        {
            _web.TextsByUrlPart[$"/{id}/x/small.jpg"] = "new";
            _web.TextsByUrlPart[$"/{id}/library_600x900.jpg"] = id == 1 ? "old" : "new";
        }

        Assert.Equal([("Same", false), ("Changed", false), ("Changed", true), ("Never moved", false)], (await SearchAsync()).Select(c => (c.GameName, c.IsOlder)));

        _web.TextsByUrlPart["/1/library_600x900_2x.jpg"] = "large";
        var older = (await SearchAsync()).Single(c => c.IsOlder);

        Assert.Equal(new Uri(ImageFolder + "1/library_600x900.jpg"), older.PreviewUri);
        Assert.Equal(new Uri(ImageFolder + "1/library_600x900_2x.jpg"), older.ImageUri);
    }

    [Fact]
    public async Task Finds_nothing_for_an_unknown_name()
    {
        _web.TextsByUrlPart["/storesearch/"] = """{"total":0,"items":[]}""";

        Assert.Empty(await SearchAsync());
        Assert.Single(_web.RequestedUrls);
    }

    [Fact]
    public async Task Explains_when_Steam_is_not_available()
    {
        await AssertNotReachedAsync();

        _web.TextsByUrlPart["/storesearch/"] = "<html>Maintenance</html>";
        await AssertNotReachedAsync();

        _web.Error = new TaskCanceledException();
        await AssertNotReachedAsync();
    }

    [Fact]
    public async Task Stops_when_cancelled() =>
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _search.SearchAsync("Celeste", new CancellationToken(canceled: true)));

    private async Task AssertNotReachedAsync() =>
        Assert.Contains("can't be reached", (await Assert.ThrowsAsync<SortException>(() => SearchAsync())).Message);
}
