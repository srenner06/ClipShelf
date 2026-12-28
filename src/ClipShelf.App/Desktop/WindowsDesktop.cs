using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using ClipShelf.Core;
using ClipShelf.Core.Clips;
using ClipShelf.UI.Desktop;

namespace ClipShelf.App.Desktop;

internal sealed class WindowsDesktop : IDesktop
{
    private static readonly string Explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");

    public VideoEditor? FindVideoEditor(string? chosenPath) => VideoEditorLocator.Find(chosenPath);

    public void StartVideoEditor(VideoEditor editor)
    {
        if (!File.Exists(editor.Path))
            throw new SortException(Texts.EditorMissing.With(editor.Path));

        Run(() => Process.StartAndForget(editor.Path));
    }

    public void OpenWithDefaultApp(string path) => Run(() => OpenWithShell(path));

    public void OpenFolder(string folder) => Run(() => Process.StartAndForget(Explorer, [folder]));

    public void ShowInFolder(string path)
    {
        if (!Path.Exists(path))
            throw new SortException(Texts.FileMissing.With(Path.GetFileName(path)));

        Run(() => Process.StartAndForget(new ProcessStartInfo(Explorer, $"/select,\"{path}\"")));
    }

    public void OpenLink(Uri link) => Run(() => OpenWithShell(link.AbsoluteUri));

    public void OpenInstalledApps() => Run(() => OpenWithShell("ms-settings:appsfeatures"));

    public void CopyText(string text)
    {
        try
        {
            Clipboard.SetDataObject(text, copy: true, retryTimes: 5, retryDelay: 50);
        }
        catch (ExternalException ex)
        {
            throw new SortException(Texts.ClipboardInUse, ex);
        }
    }

    private static void OpenWithShell(string target)
    {
        using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
    }

    private static void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Win32Exception ex)
        {
            throw new SortException(ex.Message, ex);
        }
    }
}
