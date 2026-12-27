using System.Reflection;
using ClipShelf.Core.Updates;
using Velopack;
using Velopack.Sources;

namespace ClipShelf.App;

internal sealed class VelopackUpdateClient : IUpdateClient
{
    private const string RepositoryUrl = "https://github.com/srenner06/ClipShelf";

    private readonly UpdateManager _manager = new(new GithubSource(RepositoryUrl, accessToken: null, prerelease: false));
    private UpdateInfo? _update;

    public string CurrentVersion { get; } = typeof(VelopackUpdateClient).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    public bool IsInstalled => _manager.IsInstalled;

    public async Task<AvailableUpdate?> FindAsync()
    {
        _update = await _manager.CheckForUpdatesAsync();
        return _update is { TargetFullRelease: var release }
            ? new AvailableUpdate(release.Version.ToString(), release.NotesMarkdown ?? "")
            : null;
    }

    public Task DownloadAsync(Action<int> reportPercent) => _manager.DownloadUpdatesAsync(GetUpdate(), reportPercent);

    public void InstallAndRestart()
    {
        _manager.WaitExitThenApplyUpdates(GetUpdate().TargetFullRelease);
        Application.OpenForms.OfType<MainForm>().Single().BeginInvoke(Application.Exit);
    }

    private UpdateInfo GetUpdate() => _update ?? throw new InvalidOperationException("There is no update to install.");
}
