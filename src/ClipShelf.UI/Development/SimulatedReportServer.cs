using System.Net;

namespace ClipShelf.UI.Development;

internal sealed class SimulatedReportServer : DelegatingHandler
{
    public SimulatedReportServer()
        : base(new HttpClientHandler())
    {
    }

    public bool SendsForReal { get; set; }

    public bool RejectsReports { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (SendsForReal)
            return await base.SendAsync(request, cancellationToken);

        await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        return new HttpResponseMessage(RejectsReports ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK);
    }
}
