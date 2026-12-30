using AgentsToolkit.Backend.Demo;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Installations;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.MachineHost.Sessions;
using AgentsToolkit.MachineHost.State;
using Microsoft.Extensions.DependencyInjection;

namespace AgentsToolkit.Backend.Composition;

/// <summary>
///     A screenshot run's made-up machine: its state (never saved), its sessions and its installs. Nothing is read from
///     the computer.
/// </summary>
internal static class DemoServices
{
    public static void AddDemo(this IServiceCollection services, BackendOptions options)
    {
        var demo = new DemoData(options.Os, DateTimeOffset.UtcNow);
        services.AddSingleton(demo);
        services.AddSingleton(new OpenedState(demo.State(Language.En), false));
        services.AddSingleton<ISessionSource>(demo);
        services.AddSingleton<IInstallationService>(sp => new DemoInstallationService(
            sp.GetRequiredService<IAgentsService>(), options.Os, DemoVersions.Snapshot(options.Os, demo.Home),
            agent => DemoVersions.Feed(agent, DateTimeOffset.UtcNow),
            DemoVersions.Environment(options.Os, demo.Home) with
            {
                AgyBackups = sp.GetRequiredService<AppState>().Paths.AgyBackupsDir
            }));
    }
}
