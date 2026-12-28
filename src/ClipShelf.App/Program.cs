using System.Reflection;
using ClipShelf.App.Desktop;
using ClipShelf.Core;
using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Updates;
using ClipShelf.UI;
using ClipShelf.UI.Appearance;
using ClipShelf.UI.Desktop;
using Microsoft.Extensions.DependencyInjection;
using Velopack;
#if DEBUG
using ClipShelf.App.Development;
using ClipShelf.UI.Development;
#endif

namespace ClipShelf.App;

internal static class Program
{
    public const string DataFolderVariable = "CLIPSHELF_DATA";

    [STAThread]
    private static void Main()
    {
        VelopackApp.Build().OnBeforeUninstallFastCallback(_ => DeleteBrowserData()).Run();

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

        var services = new ServiceCollection();
        services.AddWindowsFormsBlazorWebView();
        services.AddClipShelfCore(GetDataFolder(), GetReportDsn());
        services.AddClipShelfUI();
        services.AddSingleton<IFolderPicker, WindowsFolderPicker>();
        services.AddSingleton<WebViewMediaSource>();
        services.AddSingleton<WebViewFileDrops>();
        services.AddSingleton<IMediaSource>(p => p.GetRequiredService<WebViewMediaSource>());
        services.AddSingleton<IProgramPicker, WindowsProgramPicker>();
        services.AddSingleton<IVideoPicker, WindowsVideoPicker>();
        services.AddSingleton<IImagePicker, WindowsImagePicker>();
        services.AddSingleton<IDesktop, WindowsDesktop>();
        services.AddSingleton<IVideoInfo, WindowsVideoInfo>();
        services.AddSingleton<IFolderAccess, WindowsFolderAccess>();
        services.AddSingleton<ISystemTheme, WindowsTheme>();
        services.AddSingleton<IRecycleBin, WindowsRecycleBin>();
        services.AddSingleton<IUpdateClient, VelopackUpdateClient>();
        services.AddSingleton<ErrorDialog>();
        services.AddSingleton<UnhandledErrors>();
#if DEBUG
        services.AddBlazorWebViewDeveloperTools();
        services.AddDevelopmentTools();
        services.AddSingleton<IAppLauncher, AppLauncher>();
#endif

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<UnhandledErrors>().Watch();

        var settings = provider.GetRequiredService<SettingsStore>().Load();
        AppLanguage.Use(settings.Language);

        var theme = provider.GetRequiredService<ThemeState>();
        theme.Use(settings.Theme);
        Application.SetColorMode(theme.IsDark ? SystemColorMode.Dark : SystemColorMode.Classic);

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

    private static string? GetReportDsn() =>
        typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "ReportDsn")?.Value;

    private static string GetDataFolder() =>
        Environment.GetEnvironmentVariable(DataFolderVariable) is { Length: > 0 } folder
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClipShelf");
}
