namespace ClipShelf.Core.Errors;

public static class GitHubIssue
{
    // Windows does not reliably open links longer than 2083 characters.
    public const int MaxLinkLength = 2000;

    public const string NewIssueUrl = "https://github.com/srenner06/ClipShelf/issues/new";

    private const int MaxTitleLength = 120;
    private const int MaxCommentLength = 300;
    private const string BlockingNote = "I can't use ClipShelf because of this error.";
    private const string ShortenedNote = "(shortened, the rest is in errors.log)";

    public static Uri CreateLink(ErrorReport report, ErrorFeedback feedback)
    {
        var title = Shorten(report.Title, MaxTitleLength);
        var shortComment = Shorten(feedback.Comment.Trim(), MaxCommentLength);
        var note = feedback.IsBlocking ? $"{BlockingNote}\n\n" : "";
        var lines = report.Details.ReplaceLineEndings("\n").Split('\n');

        var link = CreateLink(title, shortComment, note, lines);
        for (var count = lines.Length - 1; count > 0 && link.AbsoluteUri.Length > MaxLinkLength; count--)
            link = CreateLink(title, shortComment, note, lines.Take(count).Append(ShortenedNote));

        return link.AbsoluteUri.Length <= MaxLinkLength ? link : CreateLink(title, "", note, [ShortenedNote]);
    }

    private static Uri CreateLink(string title, string comment, string note, IEnumerable<string> lines)
    {
        var body = $"**What were you doing?**\n{comment}\n\n{note}**Details**\n```\n{string.Join('\n', lines)}\n```\n";
        return new Uri($"{NewIssueUrl}?title={Uri.EscapeDataString(title)}&body={Uri.EscapeDataString(body)}");
    }

    private static string Shorten(string text, int maxLength)
    {
        if (text.Length <= maxLength)
            return text;

        var length = char.IsHighSurrogate(text, maxLength - 1) ? maxLength - 1 : maxLength;
        return $"{text.Substring(0, length)}…";
    }
}
