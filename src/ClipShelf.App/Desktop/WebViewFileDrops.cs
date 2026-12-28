using ClipShelf.UI.Desktop;
using Microsoft.Web.WebView2.Core;

namespace ClipShelf.App.Desktop;

internal sealed class WebViewFileDrops
{
    private const string MessagePrefix = "clipshelf-files:";

    private readonly FileDrops _drops;

    public WebViewFileDrops(FileDrops drops)
    {
        _drops = drops;
    }

    public void Attach(CoreWebView2 webView) => webView.WebMessageReceived += (_, e) =>
    {
        var message = e.TryGetWebMessageAsString();
        if (!message.StartsWith(MessagePrefix, StringComparison.Ordinal))
            return;

        var paths = e.AdditionalObjects.OfType<CoreWebView2File>().Select(f => f.Path).Where(p => p.Length > 0).ToArray();
        _drops.Report(message.Substring(MessagePrefix.Length), paths);
    };
}
