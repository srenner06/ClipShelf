using ClipShelf.Core.Errors;

namespace ClipShelf.Core.Tests.Errors;

public sealed class GitHubIssueTests
{
    [Fact]
    public void Fills_in_title_comment_and_details()
    {
        var link = GitHubIssue.CreateLink(CreateReport("Größe & Name #1", "line 1\r\nline 2"), new ErrorFeedback(" Sorting a clip ", false));

        Assert.StartsWith($"{GitHubIssue.NewIssueUrl}?title=", link.AbsoluteUri);
        Assert.Equal("IOException: Größe & Name #1", GetValue(link, "title"));
        Assert.Contains("Sorting a clip\n", GetValue(link, "body"));
        Assert.DoesNotContain("I can't use ClipShelf", GetValue(link, "body"));
        Assert.Contains("```\nline 1\nline 2\n```", GetValue(link, "body"));
    }

    [Fact]
    public void Shortens_long_details_from_the_end()
    {
        var details = string.Join("\n", Enumerable.Range(1, 500).Select(i => $"   at Some.Method{i}()"));

        var link = GitHubIssue.CreateLink(CreateReport("Failed", details), new ErrorFeedback("Comment", true));

        var body = GetValue(link, "body");
        Assert.True(link.AbsoluteUri.Length <= GitHubIssue.MaxLinkLength);
        Assert.Contains("Some.Method1()", body);
        Assert.DoesNotContain("Some.Method500()", body);
        Assert.Contains("errors.log", body);
        Assert.Contains("Comment", body);
        Assert.Contains("I can't use ClipShelf", body);
    }

    [Fact]
    public void Stays_short_when_everything_is_long()
    {
        var text = string.Concat(Enumerable.Repeat("🎮游戏", 1000));

        var link = GitHubIssue.CreateLink(CreateReport(text, text), new ErrorFeedback(text, true));

        Assert.True(link.AbsoluteUri.Length <= GitHubIssue.MaxLinkLength);
        Assert.DoesNotContain('\uFFFD', GetValue(link, "title"));
    }

    private static ErrorReport CreateReport(string message, string details) =>
        new(DateTimeOffset.Now, "1.3.0", details, [new ErrorCause("IOException", message, [])]);

    private static string GetValue(Uri link, string name) =>
        Uri.UnescapeDataString(link.Query.Substring(1).Split('&').Single(p => p.StartsWith($"{name}=", StringComparison.Ordinal)).Substring(name.Length + 1));
}
