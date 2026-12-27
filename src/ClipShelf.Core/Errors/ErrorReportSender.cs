using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClipShelf.Core.Clips;

namespace ClipShelf.Core.Errors;

public sealed class ErrorReportSender
{
    private static readonly JsonSerializerOptions JsonOptions = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    // GlitchTip alerts only once per group, so blocking reports need a group of their own.
    private static readonly string[] BlockingGroup = ["{{ default }}", "blocking"];

    private readonly HttpClient _client;
    private Uri? _endpoint;
    private string _key = "";

    public ErrorReportSender(HttpClient client, string? dsn)
    {
        _client = client;
        TryUse(dsn);
    }

    public bool IsAvailable => _endpoint is not null;

    public bool TryUse(string? dsn)
    {
        if (!Uri.TryCreate(dsn, UriKind.Absolute, out var address) || address.UserInfo.Length == 0)
            return false;

        _key = address.UserInfo;
        _endpoint = new Uri($"{address.GetLeftPart(UriPartial.Scheme)}{address.Authority}/api{address.AbsolutePath}/envelope/");
        return true;
    }

    public async Task SendAsync(ErrorReport report, ErrorFeedback feedback, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint)
        {
            Content = new StringContent(CreateEnvelope(report, feedback), Encoding.UTF8, "application/x-sentry-envelope"),
        };
        request.Headers.Add("X-Sentry-Auth", $"Sentry sentry_version=7, sentry_client=clipshelf/{report.Version}, sentry_key={_key}");

        try
        {
            using var response = await _client.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new SortException(Texts.ReportNotSent, ex);
        }
    }

    private static string CreateEnvelope(ErrorReport report, ErrorFeedback feedback)
    {
        var id = Guid.NewGuid().ToString("N");
        var content = new
        {
            event_id = id,
            timestamp = $"{report.Time.UtcDateTime:s}Z",
            platform = "csharp",
            level = feedback.IsBlocking ? "fatal" : "error",
            environment = feedback.IsBlocking ? "blocking" : "usable",
            fingerprint = feedback.IsBlocking ? BlockingGroup : null,
            release = report.Version,
            contexts = new
            {
                os = new { name = "Windows", version = Environment.OSVersion.Version.ToString() },
                runtime = new { name = ".NET", version = Environment.Version.ToString() },
            },
            exception = new { values = report.Causes.Reverse().Select(CreateException) },
            extra = new { comment = feedback.Comment.Trim(), details = report.Details, architecture = RuntimeInformation.OSArchitecture.ToString() },
        };

        return string.Join('\n', JsonSerializer.Serialize(new { event_id = id }), """{"type":"event"}""", JsonSerializer.Serialize(content, JsonOptions), "");
    }

    private static object CreateException(ErrorCause cause) => new
    {
        type = cause.Type,
        value = cause.Message,
        stacktrace = cause.Frames.Count == 0 ? null : new
        {
            frames = cause.Frames.Reverse().Select(f => new
            {
                module = f.Type,
                function = f.Method,
                filename = f.FileName,
                lineno = f.Line == 0 ? (int?)null : f.Line,
                in_app = f.Type.StartsWith("ClipShelf.", StringComparison.Ordinal),
            }),
        },
    };
}
