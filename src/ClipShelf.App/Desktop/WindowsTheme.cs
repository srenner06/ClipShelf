using ClipShelf.UI.Desktop;

namespace ClipShelf.App.Desktop;

internal sealed class WindowsTheme : ISystemTheme
{
    public bool IsDark => Application.SystemColorMode == SystemColorMode.Dark;
}
