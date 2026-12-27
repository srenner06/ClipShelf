using ClipShelf.Core.Clips;
using ClipShelf.Core.Tests.Helpers;
using ClipShelf.Core.YouTube;

namespace ClipShelf.Core.Tests.YouTube;

public sealed class YouTubeLookupTests : IDisposable
{
    private const string VideoId = "jNQXAC9IVRw";
    private const string Page = """
        <script>var a = {"videoDetails":{"title":"Another one","shortDescription":"Wrong"}};
        var b = {"videoDetails":{"videoId":"jNQXAC9IVRw","title":"Page title","shortDescription":"First \"line\"\nGrüße 🎮"},"next":{}};</script>
        """;

    private readonly FakeWeb _web = new();
    private readonly HttpClient _client;
    private readonly YouTubeLookup _lookup;

    public YouTubeLookupTests()
    {
        _client = new HttpClient(_web);
        _lookup = new YouTubeLookup(_client);
    }

    public void Dispose() => _client.Dispose();

    private Task<YouTubeDetails?> FindAsync(string link = "https://youtu.be/" + VideoId) =>
        _lookup.FindAsync(YouTubeLink.Parse(link)!, TestContext.Current.CancellationToken);

    [Theory]
    [InlineData("youtu.be/jNQXAC9IVRw?si=abc", VideoId)]
    [InlineData("https://www.youtube.com/watch?list=x&v=jNQXAC9IVRw&t=5", VideoId)]
    [InlineData("https://youtube.com/shorts/jNQXAC9IVRw", VideoId)]
    [InlineData("https://www.youtube.com/live/jNQXAC9IVRw?feature=share", VideoId)]
    [InlineData("https://studio.youtube.com/video/jNQXAC9IVRw/edit", VideoId)]
    [InlineData("https://www.youtube.com/@someone", null)]
    [InlineData("https://www.youtube.com/watch?v=short", null)]
    [InlineData("https://www.youtube.com/playlist?list=PL123", null)]
    public void Reads_the_video_id(string link, string? expected) =>
        Assert.Equal(expected, YouTubeLink.GetVideoId(YouTubeLink.Parse(link)!));

    [Fact]
    public async Task Finds_title_and_description()
    {
        _web.EmbedText = """{"title":"Real title"}""";
        _web.PageText = Page;

        Assert.Equal(new YouTubeDetails("Real title", "First \"line\"\nGrüße 🎮"), await FindAsync());
        Assert.All(_web.RequestedUrls, url => Assert.StartsWith("https://www.youtube.com/", url));
    }

    [Fact]
    public async Task Uses_the_page_when_the_title_is_missing()
    {
        _web.PageText = Page;

        Assert.Equal("Page title", (await FindAsync())?.Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("<html>Before you continue</html>")]
    [InlineData("""{"videoDetails":{"videoId":"jNQXAC9IVRw","title":""")]
    public async Task Finds_only_the_title_when_the_page_is_unreadable(string? page)
    {
        _web.EmbedText = """{"title":"Real title"}""";
        _web.PageText = page;

        Assert.Equal(new YouTubeDetails("Real title", null), await FindAsync());
    }

    [Fact]
    public async Task Finds_nothing_for_a_video_YouTube_does_not_show()
    {
        _web.PageText = """{"videoDetails":{"videoId":"jNQXAC9IVRw","title":""}}""";

        Assert.Null(await FindAsync());
    }

    [Fact]
    public async Task Explains_what_went_wrong()
    {
        Assert.Contains("single video", (await Assert.ThrowsAsync<SortException>(() => FindAsync("youtube.com/@someone"))).Message);

        _web.Error = new HttpRequestException();
        Assert.Contains("can't be reached", (await Assert.ThrowsAsync<SortException>(() => FindAsync())).Message);

        _web.Error = new TaskCanceledException();
        Assert.Contains("can't be reached", (await Assert.ThrowsAsync<SortException>(() => FindAsync())).Message);
    }

    [Fact]
    public async Task Stops_when_cancelled() =>
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _lookup.FindAsync(YouTubeLink.Parse("youtu.be/" + VideoId)!, new CancellationToken(canceled: true)));
}
