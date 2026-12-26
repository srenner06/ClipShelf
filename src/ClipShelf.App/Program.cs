using ClipShelf.Core;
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
        services.AddClipShelfCore(GetDataFolder());
        services.AddClipShelfUI();
        services.AddSingleton<IFolderPicker, WindowsFolderPicker>();
        services.AddSingleton<WebViewMediaSource>();
        services.AddSingleton<IMediaSource>(p => p.GetRequiredService<WebViewMediaSource>());
        services.AddSingleton<IProgramPicker, WindowsProgramPicker>();
        services.AddSingleton<IVideoPicker, WindowsVideoPicker>();
        services.AddSingleton<IImagePicker, WindowsImagePicker>();
        services.AddSingleton<IDesktop, WindowsDesktop>();
        services.AddSingleton<IVideoInfo, WindowsVideoInfo>();
        services.AddSingleton<IFolderAccess, WindowsFolderAccess>();
        services.AddSingleton<IRecycleBin, WindowsRecycleBin>();
#if DEBUG
        services.AddBlazorWebViewDeveloperTools();
#endif

        using var provider = services.BuildServiceProvider();
        var settings = provider.GetRequiredService<SettingsStore>().Load();
        _ = Task.Run(() => FileMover.DeleteLeftovers(settings));
        Application.Run(new MainForm(provider));
    }

    private static string GetDataFolder() =>
        Environment.GetEnvironmentVariable("CLIPSHELF_DATA") is { Length: > 0 } folder
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClipShelf");
}
