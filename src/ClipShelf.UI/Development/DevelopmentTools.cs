using ClipShelf.Core.Errors;
using ClipShelf.Core.Updates;
using Microsoft.Extensions.DependencyInjection;

namespace ClipShelf.UI.Development;

public static class DevelopmentTools
{
    public static IServiceCollection AddDevelopmentTools(this IServiceCollection services)
    {
        services.AddSingleton<SimulatedUpdateClient>();
        services.AddSingleton<IUpdateClient>(p => p.GetRequiredService<SimulatedUpdateClient>());
        services.AddSingleton<SimulatedReportServer>();
        services.AddSingleton(p => new ErrorReportSender(
            new HttpClient(p.GetRequiredService<SimulatedReportServer>()) { Timeout = TimeSpan.FromSeconds(15) },
            ReportDestination.SimulatedDsn));
        services.AddSingleton<ReportDestination>();
        services.AddSingleton<ScenarioRunner>();
        return services;
    }
}
