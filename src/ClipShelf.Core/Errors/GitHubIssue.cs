namespace ClipShelf.Core.Errors;

public static class GitHubIssue
{
    // Windows does not reliably open links longer than 2083 characters.
    public const int MaxLinkLength = 2000;

    public static readonly Uri IdeaLink = CreateLink("idea.yml");

    private const string NewIssueUrl = "https://github.com/srenner06/ClipShelf/issues/new";
    private const int MaxTitleLength = 120;
    private const int MaxCommentLength = 300;
    private const string BlockingNote = "I can't use ClipShelf because of this error.";
    private const string ShortenedNote = "(shortened, the rest is in errors.log)";

    public static Uri CreateBugLink(string version) => CreateLink("bug.yml", ("version", version));

    public static Uri CreateLink(ErrorReport report, ErrorFeedback feedback)
    {
        var comment = Shorten(feedback.Comment.Trim(), MaxCommentLength);
        var lines = report.Details.ReplaceLineEndings("\n").Split('\n');

        var link = CreateLink(report, feedback, comment, lines);
        for (var count = lines.Length - 1; count > 0 && link.AbsoluteUri.Length > MaxLinkLength; count--)
            link = CreateLink(report, feedback, comment, lines.Take(count).Append(ShortenedNote));

        return link.AbsoluteUri.Length <= MaxLinkLength ? link : CreateLink(report, feedback, "", [ShortenedNote]);
    }

    private static Uri CreateLink(ErrorReport report, ErrorFeedback feedback, string comment, IEnumerable<string> details) =>
        CreateLink(
            "bug.yml",
            ("title", Shorten(report.Title, MaxTitleLength)),
            ("what-happened", feedback.IsBlocking ? $"{comment}\n\n{BlockingNote}".Trim() : comment),
            ("version", report.Version),
            ("error-details", string.Join('\n', details)));

    private static Uri CreateLink(string form, params IEnumerable<(string Field, string Text)> texts) =>
        new($"{NewIssueUrl}?template={form}{string.Concat(texts.Select(t => $"&{t.Field}={Uri.EscapeDataString(t.Text)}"))}");

    private static string Shorten(string text, int maxLength)
    {
        if (text.Length <= maxLength)
            return text;

        var length = char.IsHighSurrogate(text, maxLength - 1) ? maxLength - 1 : maxLength;
        return $"{text.Substring(0, length)}…";
    }
}
