using System.Diagnostics;
using ClipShelf.UI.Development;

namespace ClipShelf.App.Development;

internal sealed class AppLauncher : IAppLauncher
{
    public async Task RunAsync(string dataFolder)
    {
        var startInfo = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
        startInfo.Environment[Program.DataFolderVariable] = dataFolder;

        using var process = Process.Start(startInfo)!;
        await process.WaitForExitAsync();
    }
}
