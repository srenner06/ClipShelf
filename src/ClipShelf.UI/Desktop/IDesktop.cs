namespace ClipShelf.UI.Desktop;

public interface IDesktop
{
    VideoEditor? FindVideoEditor(string? chosenPath);

    void StartVideoEditor(VideoEditor editor);

    void OpenWithDefaultApp(string path);

    void OpenFolder(string folder);

    void ShowInFolder(string path);

    void OpenLink(Uri link);

    void OpenInstalledApps();

    void CopyText(string text);
}
