using System.Diagnostics;
using ClipShelf.UI.Desktop;
using Microsoft.Win32;

namespace ClipShelf.App.Desktop;

internal static class VideoEditorLocator
{
    private const string DaVinciProjectExtension = ".drp";

    public static VideoEditor? Find(string? chosenPath) =>
        (chosenPath ?? FindDaVinciResolve()) is { } path ? new VideoEditor(GetName(path), path) : null;

    private static string? FindDaVinciResolve()
    {
        using var extension = Registry.ClassesRoot.OpenSubKey(DaVinciProjectExtension);
        if (extension?.GetValue(null) is not string { Length: > 0 } fileType)
            return null;

        using var command = Registry.ClassesRoot.OpenSubKey($@"{fileType}\shell\open\command");
        var path = (command?.GetValue(null) as string)?.Split('"', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return File.Exists(path) ? path : null;
    }

    private static string GetName(string path)
    {
        var name = File.Exists(path) ? FileVersionInfo.GetVersionInfo(path).FileDescription?.Trim() : null;
        return string.IsNullOrEmpty(name) ? Path.GetFileNameWithoutExtension(path) : name;
    }
}
