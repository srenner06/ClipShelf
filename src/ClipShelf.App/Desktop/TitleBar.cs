using System.Runtime.InteropServices;

namespace ClipShelf.App.Desktop;

internal static class TitleBar
{
    private const int UseImmersiveDarkMode = 20;

    public static void SetDark(IntPtr window, bool isDark)
    {
        var value = isDark ? 1 : 0;
        _ = DwmSetWindowAttribute(window, UseImmersiveDarkMode, ref value, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int valueSize);
}
