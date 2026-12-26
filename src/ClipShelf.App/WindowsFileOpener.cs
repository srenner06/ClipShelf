using System.Diagnostics;
using ClipShelf.UI;

namespace ClipShelf.App;

internal sealed class WindowsFileOpener : IFileOpener
{
    public void OpenWithDefaultApp(string path)
    {
        using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
