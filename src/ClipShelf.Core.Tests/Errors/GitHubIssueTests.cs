using ClipShelf.Core.Errors;

namespace ClipShelf.Core.Tests.Errors;

public sealed class GitHubIssueTests
{
    [Fact]
    public void Fills_in_title_comment_and_details()
    {
        var link = GitHubIssue.CreateLink(CreateReport("Größe & Name #1", "line 1\r\nline 2"), new ErrorFeedback(" Sorting a clip ", false));

        Assert.StartsWith("https://github.com/srenner06/ClipShelf/issues/new?template=bug.yml&", link.AbsoluteUri);
        Assert.Equal("IOException: Größe & Name #1", GetValue(link, "title"));
        Assert.Equal("Sorting a clip", GetValue(link, "what-happened"));
        Assert.Equal("Yes", GetValue(link, "still-usable"));
        Assert.Equal("1.3.0", GetValue(link, "version"));
        Assert.Equal("line 1\nline 2", GetValue(link, "error-details"));
    }

    [Fact]
    public void Shortens_long_details_from_the_end()
    {
        var details = string.Join("\n", Enumerable.Range(1, 500).Select(i => $"   at Some.Method{i}()"));

        var link = GitHubIssue.CreateLink(CreateReport("Failed", details), new ErrorFeedback("Comment", true));

        var shortened = GetValue(link, "error-details");
        Assert.True(link.AbsoluteUri.Length <= GitHubIssue.MaxLinkLength);
        Assert.Contains("Some.Method1()", shortened);
        Assert.DoesNotContain("Some.Method500()", shortened);
        Assert.Contains("errors.log", shortened);
        Assert.Equal("Comment", GetValue(link, "what-happened"));
        Assert.Equal("No", GetValue(link, "still-usable"));
    }

    [Fact]
    public void Stays_short_when_everything_is_long()
    {
        var text = string.Concat(Enumerable.Repeat("🎮游戏", 1000));

        var link = GitHubIssue.CreateLink(CreateReport(text, text), new ErrorFeedback(text, true));

        Assert.True(link.AbsoluteUri.Length <= GitHubIssue.MaxLinkLength);
        Assert.DoesNotContain('\uFFFD', GetValue(link, "title"));
    }

    [Fact]
    public void Uses_only_forms_and_fields_that_exist()
    {
        var links = new[]
        {
            GitHubIssue.CreateLink(CreateReport("Failed", "Details"), new ErrorFeedback("Comment", true)),
            GitHubIssue.CreateBugLink("1.4.0"),
            GitHubIssue.IdeaLink,
        };

        foreach (var link in links)
        {
            var form = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "IssueForms", GetValue(link, "template")));
            var fields = link.Query.Substring(1).Split('&').Select(p => p.Split('=')[0]).Except(["template", "title"]);

            Assert.All(fields, f => Assert.Contains($"    id: {f}", form));
        }
    }

    private static ErrorReport CreateReport(string message, string details) =>
        new(DateTimeOffset.Now, "1.3.0", details, [new ErrorCause("IOException", message, [])]);

    private static string GetValue(Uri link, string name) =>
        Uri.UnescapeDataString(link.Query.Substring(1).Split('&').Single(p => p.StartsWith($"{name}=", StringComparison.Ordinal)).Substring(name.Length + 1));
}
