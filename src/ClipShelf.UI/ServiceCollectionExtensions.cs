using ClipShelf.UI.Appearance;
using ClipShelf.UI.Deletion;
using ClipShelf.UI.Desktop;
using ClipShelf.UI.Library;
using ClipShelf.UI.Previews;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace ClipShelf.UI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddClipShelfUI(this IServiceCollection services)
    {
        services.AddMudServices(config => config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomRight);
        services.AddTransient<MudLocalizer, ComponentLocalizer>();
        services.AddSingleton<ThemeState>();
        services.AddSingleton<ZoomState>();
        services.AddSingleton<ClipPreviews>();
        services.AddSingleton<FileDrops>();
        services.AddScoped<ErrorNotifier>();
        services.AddScoped<DeletionPrompt>();
        services.AddScoped<LibraryView>();
        return services;
    }
}
