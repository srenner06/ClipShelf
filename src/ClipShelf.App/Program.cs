using ClipShelf.App.Desktop;
using ClipShelf.Core;
using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Updates;
using ClipShelf.UI;
using ClipShelf.UI.Desktop;
using Microsoft.Extensions.DependencyInjection;
using Velopack;

namespace ClipShelf.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        VelopackApp.Build().OnBeforeUninstallFastCallback(_ => DeleteBrowserData()).Run();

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
        services.AddSingleton<IUpdateClient, VelopackUpdateClient>();
#if DEBUG
        services.AddBlazorWebViewDeveloperTools();
#endif

        using var provider = services.BuildServiceProvider();
        var settings = provider.GetRequiredService<SettingsStore>().Load();
        AppLanguage.Use(settings.Language);

        _ = Task.Run(() => FileMover.DeleteLeftovers(settings));
        if (settings.ChecksForUpdates)
            _ = Task.Run(provider.GetRequiredService<AppUpdater>().TryCheckAsync);

        Application.Run(new MainForm(provider));
    }

    private static void DeleteBrowserData()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClipShelf.WebView2");
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static string GetDataFolder() =>
        Environment.GetEnvironmentVariable("CLIPSHELF_DATA") is { Length: > 0 } folder
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClipShelf");
}
