using Microsoft.Extensions.DependencyInjection;

namespace ClipShelf.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddClipShelfCore(this IServiceCollection services, string dataFolder)
    {
        services.AddSingleton(new SettingsStore(dataFolder));
        services.AddSingleton<ClipSorter>();
        return services;
    }
}
