namespace ClipShelf.Core.Errors;

public sealed record ErrorReport(DateTimeOffset Time, string Version, string Details, IReadOnlyList<ErrorCause> Causes)
{
    public string Title => $"{Causes[0].Type}: {Causes[0].Message.ReplaceLineEndings(" ")}";
}
