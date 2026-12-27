using ClipShelf.Core.Settings;
using ClipShelf.UI.Desktop;
using Microsoft.Web.WebView2.Core;

namespace ClipShelf.App.Desktop;

internal sealed class WebViewMediaSource : IMediaSource
{
    private const string HostName = "library.clipshelf.example";

    private readonly SettingsStore _settingsStore;
    private CoreWebView2? _webView;
    private string? _mappedFolder;

    public WebViewMediaSource(SettingsStore settingsStore)
    {
        _settingsStore = settingsStore;
    }

    public void Attach(CoreWebView2 webView)
    {
        _webView = webView;

        if (_settingsStore.Load().LibraryFolder is { } folder)
            TryChangeFolder(folder);
    }

    public bool TryChangeFolder(string libraryFolder)
    {
        if (_webView is null || _mappedFolder == libraryFolder || !Directory.Exists(libraryFolder))
            return false;

        _webView.SetVirtualHostNameToFolderMapping(HostName, libraryFolder, CoreWebView2HostResourceAccessKind.DenyCors);
        _mappedFolder = libraryFolder;
        return true;
    }

    public string? GetUrl(string path, long version = 0)
    {
        if (_mappedFolder is null)
            return null;

        var segments = Path.GetRelativePath(_mappedFolder, path)
            .Split(Path.DirectorySeparatorChar)
            .Select(Uri.EscapeDataString);

        return $"https://{HostName}/{string.Join('/', segments)}{(version == 0 ? "" : $"?v={version}")}";
    }
}
