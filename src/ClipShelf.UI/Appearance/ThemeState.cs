using ClipShelf.Core.Settings;
using ClipShelf.UI.Desktop;

namespace ClipShelf.UI.Appearance;

public sealed class ThemeState
{
    private readonly ISystemTheme _systemTheme;

    public ThemeState(ISystemTheme systemTheme)
    {
        _systemTheme = systemTheme;
    }

    public event Action? Changed;

    public AppTheme Theme { get; private set; } = AppTheme.Dark;

    public bool IsDark { get; private set; } = true;

    public string Background => IsDark ? ClipShelfTheme.DarkBackground : ClipShelfTheme.LightBackground;

    public void Use(AppTheme theme)
    {
        Theme = theme;
        Refresh();
    }

    public void Refresh()
    {
        var isDark = Theme == AppTheme.System ? _systemTheme.IsDark : Theme == AppTheme.Dark;
        if (isDark == IsDark)
            return;

        IsDark = isDark;
        Changed?.Invoke();
    }
}
