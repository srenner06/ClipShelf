using System.Net;

namespace ClipShelf.Core.Tests.Helpers;

internal sealed class FakeWeb : HttpMessageHandler
{
    public List<string> RequestedUrls { get; } = [];

    public string? EmbedText { get; set; }

    public string? PageText { get; set; }

    public Dictionary<string, string> TextsByUrlPart { get; } = [];

    public Exception? Error { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (Error is not null)
            return Task.FromException<HttpResponseMessage>(Error);

        var url = request.RequestUri!.AbsoluteUri;
        lock (RequestedUrls)
            RequestedUrls.Add(url);

        var text = TextsByUrlPart.FirstOrDefault(t => url.Contains(t.Key, StringComparison.Ordinal)).Value
            ?? (url.Contains("/oembed", StringComparison.Ordinal) ? EmbedText : PageText);
        return Task.FromResult(text is null
            ? new HttpResponseMessage(HttpStatusCode.NotFound)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(text) });
    }
}
