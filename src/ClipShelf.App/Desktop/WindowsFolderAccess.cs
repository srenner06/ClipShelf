using System.ComponentModel;
using System.Diagnostics;
using ClipShelf.UI.Desktop;

namespace ClipShelf.App.Desktop;

internal sealed class WindowsFolderAccess : IFolderAccess
{
    private const int CancelledByUser = 1223;
    private const string PowerShellQuotes = "'\u2018\u2019\u201A\u201B";

    public async Task<FolderAccessResult> AllowAsync()
    {
        var app = Path.Combine(AppContext.BaseDirectory, "ClipShelf.exe");
        if (!File.Exists(app))
            return FolderAccessResult.Failed;

        var startInfo = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        startInfo.ArgumentList.Add("-NoProfile");
        startInfo.ArgumentList.Add("-NonInteractive");
        startInfo.ArgumentList.Add("-Command");
        startInfo.ArgumentList.Add($"Add-MpPreference -ControlledFolderAccessAllowedApplications {Quote(app)} -ErrorAction Stop");

        try
        {
            using var process = await Task.Run(() => Process.Start(startInfo));
            if (process is null)
                return FolderAccessResult.Failed;

            await process.WaitForExitAsync();
            return process.ExitCode == 0 ? FolderAccessResult.Allowed : FolderAccessResult.Failed;
        }
        catch (Win32Exception ex)
        {
            return ex.NativeErrorCode == CancelledByUser ? FolderAccessResult.Cancelled : FolderAccessResult.Failed;
        }
    }

    public void Restart() => Application.OpenForms.OfType<MainForm>().Single().BeginInvoke(Application.Restart);

    private static string Quote(string value) =>
        $"'{string.Concat(value.Select(c => PowerShellQuotes.Contains(c) ? $"{c}{c}" : c.ToString()))}'";
}
