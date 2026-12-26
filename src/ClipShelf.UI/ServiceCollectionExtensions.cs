using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace ClipShelf.UI;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers everything the interface needs, whichever host it runs in.</summary>
    public static IServiceCollection AddClipShelfUI(this IServiceCollection services)
    {
        services.AddMudServices();
        return services;
    }
}
