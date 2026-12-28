using ClipShelf.Core.Clips;
using ClipShelf.Core.Covers;
using ClipShelf.Core.Errors;
using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Pins;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Updates;
using ClipShelf.Core.YouTube;
using Microsoft.Extensions.DependencyInjection;

namespace ClipShelf.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddClipShelfCore(this IServiceCollection services, string dataFolder, string? reportDsn)
    {
        services.AddSingleton(new SettingsStore(dataFolder));
        services.AddSingleton(new WindowStore(dataFolder));
        services.AddSingleton(new PinStore(dataFolder));
        services.AddSingleton(p => new ErrorLog(dataFolder, p.GetRequiredService<IUpdateClient>().CurrentVersion));
        services.AddSingleton(new ErrorReportSender(new HttpClient { Timeout = TimeSpan.FromSeconds(15) }, reportDsn));
        services.AddSingleton<FileMover>();
        services.AddSingleton<TransferQueue>();
        services.AddSingleton<AppUpdater>();
        services.AddSingleton<ClipSorter>();
        services.AddSingleton<ClipImporter>();
        services.AddSingleton<RecordingRenamer>();
        services.AddSingleton<VideoDeleter>();
        services.AddSingleton<ProjectDeleter>();
        services.AddSingleton<FootageArchive>();
        services.AddSingleton<SharedFootage>();
        services.AddSingleton<CoverStore>();
        services.AddSingleton<LibraryWatcher>();
        services.AddSingleton(new CoverSearch(new HttpClient { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = CoverStore.MaxSizeInBytes }));
        services.AddSingleton(new YouTubeLookup(new HttpClient { Timeout = TimeSpan.FromSeconds(15) }));
        return services;
    }
}
