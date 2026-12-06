using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations;
using AgentsTray.Core.Services.Installations.Feeds;
using AgentsTray.Core.Services.Installations.Models;
using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Sessions;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Core.Services.Subscriptions.Protection;
using AgentsTray.UI.Common.Demo;
using AgentsTray.UI.Common.Platform;
using AgentsTray.UI.Common.Shell;
using AgentsTray.UI.Components.Card;
using Microsoft.Extensions.Logging;

namespace AgentsTray.UI.Common.Hosting;

/// <summary>
///     The services the tray runs on, one of each for the app's life: the agents, the state (<see cref="AppSession" />),
///     the settings, the subscriptions, the installations and the card's data; for screenshots the made-up ones.
/// </summary>
public static class AppServices
{
    public static IServiceCollection AddAgentsTrayServices(this IServiceCollection services)
    {
        services.AddSingleton<IAgentsService>(_ => AgentsService.Default());
        services.AddSingleton(provider => AppSession.Open(Startup.Options,
            provider.GetRequiredService<IPlatformShell>().Os, provider.GetRequiredService<ILogger<AppSession>>()));
        services.AddSingleton(provider => provider.GetRequiredService<AppSession>().State);
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<ISubscriptionsService>(Subscriptions);
        services.AddSingleton<IInstallationService>(Installations);
        services.AddSingleton<ILaunchService>(Launches);
        services.AddSingleton<ISessionsService>(Sessions);
        services.AddSingleton<IHistoryService, HistoryService>();
        services.AddSingleton<ICardDataSource>(CardData);
        services.AddSingleton<IDialogs, MauiDialogs>();
        return services;
    }

    private static SubscriptionsService Subscriptions(IServiceProvider provider)
    {
        var shell = provider.GetRequiredService<IPlatformShell>();
        return new SubscriptionsService(provider.GetRequiredService<IAgentsService>(),
            provider.GetRequiredService<AppState>(), TokenProtectors.ForCurrentHost,
            new TrayCli(shell.Os, shell.CliPath), provider.GetRequiredService<ILogger<SubscriptionsService>>());
    }

    private static LaunchService Launches(IServiceProvider provider)
    {
        var shell = provider.GetRequiredService<IPlatformShell>();
        return new LaunchService(provider.GetRequiredService<IAgentsService>(),
            provider.GetRequiredService<ISettingsService>(), new TrayCli(shell.Os, shell.CliPath),
            new ProcessLauncher(shell.Os, provider.GetRequiredService<ILogger<ProcessLauncher>>()),
            provider.GetRequiredService<ILogger<LaunchService>>());
    }

    private static IInstallationService Installations(IServiceProvider provider)
    {
        var agents = provider.GetRequiredService<IAgentsService>();
        var session = provider.GetRequiredService<AppSession>();
        var state = session.State;
        if (session.Demo is { } demo)
        {
            var os = provider.GetRequiredService<IPlatformShell>().Os;
            return new DemoInstallationService(agents, os, DemoVersions.Snapshot(os, demo.Home),
                agent => DemoVersions.Feed(agent, DateTimeOffset.UtcNow),
                InstallEnvironment.Default(state.Paths.AgyBackupsDir));
        }

        return new InstallationService(agents, state.Paths, () => state.Accounts.Accounts, new HttpText());
    }

    /// <summary>
    ///     The live files: the subscription folders follow the subscriptions as they change, and an agent the newest
    ///     install scan found counts as installed too.
    /// </summary>
    private static SessionsService Sessions(IServiceProvider provider)
    {
        var os = provider.GetRequiredService<IPlatformShell>().Os;
        var agents = provider.GetRequiredService<IAgentsService>();
        var subscriptions = provider.GetRequiredService<ISubscriptionsService>();
        var installations = provider.GetRequiredService<IInstallationService>();
        var sources = SessionSources.For(provider.GetRequiredService<AppState>().Paths, os, subscriptions.FoldersOf);
        return new SessionsService(agents, sources,
            agent => agents.Find(agent).FindExecutable() is not null || installations.Last?.For(agent).IsEmpty == false,
            provider.GetRequiredService<ILogger<SessionsService>>());
    }

    /// <summary>Made-up data for screenshots, else the sessions and history of this machine.</summary>
    private static ICardDataSource CardData(IServiceProvider provider)
    {
        return provider.GetRequiredService<AppSession>().Demo is { } demo
            ? demo
            : new CardDataLoader(provider.GetRequiredService<ISessionsService>(),
                provider.GetRequiredService<IHistoryService>());
    }
}