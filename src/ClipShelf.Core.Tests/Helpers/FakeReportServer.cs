using System.Net;

namespace ClipShelf.Core.Tests.Helpers;

internal sealed class FakeReportServer : HttpMessageHandler
{
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

    public string Url { get; private set; } = "";

    public string Key { get; private set; } = "";

    public string Text { get; private set; } = "";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Url = request.RequestUri!.AbsoluteUri;
        Key = string.Join(',', request.Headers.GetValues("X-Sentry-Auth"));
        Text = await request.Content!.ReadAsStringAsync(cancellationToken);
        return new HttpResponseMessage(Status);
    }
}
