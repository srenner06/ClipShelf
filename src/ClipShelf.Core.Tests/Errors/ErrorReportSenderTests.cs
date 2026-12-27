using System.Diagnostics;
using System.Net;
using System.Text.Json;
using ClipShelf.Core.Clips;
using ClipShelf.Core.Errors;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Errors;

public sealed class ErrorReportSenderTests : IDisposable
{
    private const string Dsn = "https://abc123@errors.example.com/7";

    private readonly TemporaryFolder _data = new();
    private readonly FakeReportServer _server = new();

    public void Dispose()
    {
        _server.Dispose();
        _data.Dispose();
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("https://errors.example.com/7", false)]
    [InlineData(Dsn, true)]
    public void Is_only_available_with_an_address(string? dsn, bool expected)
    {
        Assert.Equal(expected, CreateSender(dsn).IsAvailable);
    }

    [Fact]
    public async Task Sends_the_error_with_its_cause_and_comment()
    {
        await CreateSender(Dsn).SendAsync(CreateReport(), new ErrorFeedback(" Sorting a clip ", false), TestContext.Current.CancellationToken);

        Assert.Equal("https://errors.example.com/api/7/envelope/", _server.Url);
        Assert.Contains("sentry_key=abc123", _server.Key);
        var lines = _server.Text.Split('\n');
        Assert.Equal("event", JsonDocument.Parse(lines[1]).RootElement.GetProperty("type").GetString());
        var content = JsonDocument.Parse(lines[2]).RootElement;
        var exceptions = content.GetProperty("exception").GetProperty("values").EnumerateArray().ToList();
        Assert.Equal(["IOException", "InvalidOperationException"], exceptions.Select(e => e.GetProperty("type").GetString()));
        var frame = exceptions.Last().GetProperty("stacktrace").GetProperty("frames").EnumerateArray().Last();
        Assert.Equal(nameof(Fail), frame.GetProperty("function").GetString());
        Assert.True(frame.GetProperty("in_app").GetBoolean());
        Assert.Equal("1.3.0", content.GetProperty("release").GetString());
        Assert.Equal("Sorting a clip", content.GetProperty("extra").GetProperty("comment").GetString());
    }

    [Theory]
    [InlineData(false, "error", "usable")]
    [InlineData(true, "fatal", "blocking")]
    public async Task Separates_errors_that_block_the_user(bool isBlocking, string level, string environment)
    {
        await CreateSender(Dsn).SendAsync(CreateReport(), new ErrorFeedback("", isBlocking), TestContext.Current.CancellationToken);

        var content = JsonDocument.Parse(_server.Text.Split('\n')[2]).RootElement;
        Assert.Equal(level, content.GetProperty("level").GetString());
        Assert.Equal(environment, content.GetProperty("environment").GetString());
        Assert.Equal(isBlocking, content.TryGetProperty("fingerprint", out _));
    }

    [Fact]
    public async Task Explains_when_the_report_was_not_accepted()
    {
        _server.Status = HttpStatusCode.Forbidden;

        var error = await Assert.ThrowsAsync<SortException>(() => CreateSender(Dsn).SendAsync(CreateReport(), new ErrorFeedback("", false), TestContext.Current.CancellationToken));

        Assert.IsType<HttpRequestException>(error.InnerException);
    }

    private ErrorReportSender CreateSender(string? dsn) => new(new HttpClient(_server, disposeHandler: false), dsn);

    private ErrorReport CreateReport()
    {
        try
        {
            Fail();
            throw new UnreachableException();
        }
        catch (InvalidOperationException ex)
        {
            return new ErrorLog(_data.Path, "1.3.0").Write(ex);
        }
    }

    private static void Fail() => throw new InvalidOperationException("Failed", new IOException("Disk is full"));
}
