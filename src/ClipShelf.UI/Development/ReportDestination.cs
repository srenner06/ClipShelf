using ClipShelf.Core.Errors;

namespace ClipShelf.UI.Development;

internal sealed class ReportDestination
{
    public const string SimulatedDsn = "https://key@localhost/1";

    private readonly ErrorReportSender _sender;
    private readonly SimulatedReportServer _server;

    public ReportDestination(ErrorReportSender sender, SimulatedReportServer server)
    {
        _sender = sender;
        _server = server;
    }

    public string Dsn { get; private set; } = "";

    public bool IsReal => _server.SendsForReal;

    public bool IsInvalid => Dsn.Length > 0 && !IsReal;

    public void Change(string? dsn)
    {
        Dsn = dsn?.Trim() ?? "";
        _server.SendsForReal = _sender.TryUse(Dsn);
        if (!IsReal)
            _sender.TryUse(SimulatedDsn);
    }
}
