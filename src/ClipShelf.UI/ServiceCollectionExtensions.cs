using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace ClipShelf.UI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddClipShelfUI(this IServiceCollection services)
    {
        services.AddMudServices();
        return services;
    }
}
