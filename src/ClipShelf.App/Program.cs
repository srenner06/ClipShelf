using ClipShelf.UI;
using Microsoft.Extensions.DependencyInjection;

namespace ClipShelf.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.Dark);

        var services = new ServiceCollection();
        services.AddWindowsFormsBlazorWebView();
        services.AddClipShelfUI();
#if DEBUG
        services.AddBlazorWebViewDeveloperTools();
#endif

        using var provider = services.BuildServiceProvider();
        Application.Run(new MainForm(provider));
    }
}
