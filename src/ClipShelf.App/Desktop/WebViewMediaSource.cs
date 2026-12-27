using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;
using ClipShelf.UI.Desktop;
using Microsoft.Web.WebView2.Core;

namespace ClipShelf.App.Desktop;

internal sealed class WebViewMediaSource : IMediaSource
{
    private readonly SettingsStore _settingsStore;
    private readonly Dictionary<string, string> _hostNames = new(StringComparer.OrdinalIgnoreCase);
    private CoreWebView2? _webView;

    public WebViewMediaSource(SettingsStore settingsStore)
    {
        _settingsStore = settingsStore;
    }

    public void Attach(CoreWebView2 webView)
    {
        _webView = webView;
        TryAddFolders(FolderCheck.FindReachable(_settingsStore.Load().ClipFolders));
    }

    public bool TryAddFolders(IReadOnlyList<string> folders)
    {
        var newFolders = folders.Where(f => !_hostNames.ContainsKey(f)).ToArray();
        if (_webView is null || newFolders.Length == 0)
            return false;

        foreach (var folder in newFolders)
        {
            var hostName = $"folder{_hostNames.Count + 1}.clipshelf.example";
            _webView.SetVirtualHostNameToFolderMapping(hostName, folder, CoreWebView2HostResourceAccessKind.DenyCors);
            _hostNames.Add(folder, hostName);
        }

        return true;
    }

    public string? GetUrl(string path, long version = 0)
    {
        var folder = _hostNames.Keys.Where(f => SettingsValidator.IsSameOrInside(path, f)).MaxBy(f => f.Length);
        if (folder is null)
            return null;

        var segments = Path.GetRelativePath(folder, path)
            .Split(Path.DirectorySeparatorChar)
            .Select(Uri.EscapeDataString);

        return $"https://{_hostNames[folder]}/{string.Join('/', segments)}{(version == 0 ? "" : $"?v={version}")}";
    }
}
