using AgentsTray.Backend.Api;
using AgentsTray.Backend.Demo;
using AgentsTray.Backend.Runners;
using AgentsTray.Backend.Sessions;
using AgentsTray.Backend.State;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations;
using AgentsTray.Core.Services.Installations.Feeds;
using AgentsTray.Core.Services.Installations.Models;
using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Sessions;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Core.Services.Sessions.Processes;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Core.Services.Subscriptions.Protection;
using AgentsTray.Domain.Config;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend;

/// <summary>
///     Wires a backend: the state (the saved one, or a screenshot run's made-up one), Core's services over it, the APIs
///     over them. One backend per process.
/// </summary>
public static class BackendFactory
{
    public static LocalBackend Open(BackendOptions options, ILoggerFactory loggers)
    {
        var demo = options.Demo ? new DemoData(options.Os, DateTimeOffset.UtcNow) : null;
        var opened = demo is null
            ? OpenedState.OpenSaved(loggers.CreateLogger<OpenedState>())
            : new OpenedState(demo.State(Language.En), false);
        var state = opened.State;
        var agents = AgentsService.Default();
        var cli = new TrayCli(options.Os, options.CliPath);

        var settings = new SettingsService(state, loggers.CreateLogger<SettingsService>());
        var subscriptions = new SubscriptionsService(agents, state, TokenProtectors.ForCurrentHost, cli,
            loggers.CreateLogger<SubscriptionsService>());
        var installations = demo is null
            ? (IInstallationService)new InstallationService(agents, state.Paths, () => state.Accounts.Accounts,
                new HttpText())
            : new DemoInstallationService(agents, options.Os, DemoVersions.Snapshot(options.Os, demo.Home),
                agent => DemoVersions.Feed(agent, DateTimeOffset.UtcNow),
                DemoVersions.Environment(options.Os, demo.Home) with { AgyBackups = state.Paths.AgyBackupsDir });
        var launches = new LaunchService(agents, settings, cli,
            new ProcessLauncher(options.Os, loggers.CreateLogger<ProcessLauncher>()),
            loggers.CreateLogger<LaunchService>());
        var sessionSource = (ISessionSource?)demo ?? LiveSessions(options, agents, subscriptions, installations, state.Paths, loggers);
        var runners = new RunnerRegistry(ProcessInspectors.For(options.Os).ParentId);
        var runnerActions = new RunnerActions(runners, launches, loggers.CreateLogger<RunnerActions>());

        var parts = new BackendParts(
            new BackendState(state, opened.Saved),
            new SessionsApi(sessionSource, runnerActions,
                new SessionStopper(options.Os, runnerActions, loggers.CreateLogger<SessionStopper>())),
            new SubscriptionsApi(subscriptions),
            new SettingsApi(settings),
            new InstallationsApi(installations),
            new LaunchApi(launches, state.Paths.DataDir),
            state, opened.Saved, sessionSource, installations, runners, runnerActions);
        return new LocalBackend(parts, loggers.CreateLogger<LocalBackend>());
    }

    /// <summary>
    ///     The live files: the subscription folders follow the subscriptions as they change, and an agent the newest
    ///     install scan found counts as installed too.
    /// </summary>
    private static LiveSessionSource LiveSessions(BackendOptions options, IAgentsService agents,
        ISubscriptionsService subscriptions, IInstallationService installations, Core.Paths.AppPaths paths,
        ILoggerFactory loggers)
    {
        var sources = SessionSources.For(paths, options.Os, subscriptions.FoldersOf);
        var sessions = new SessionsService(agents, sources,
            agent => agents.Find(agent).FindExecutable() is not null || installations.Last?.For(agent).IsEmpty == false,
            loggers.CreateLogger<SessionsService>());
        return new LiveSessionSource(sessions, new HistoryService(sessions, loggers.CreateLogger<HistoryService>()),
            agents.Claude.Paths);
    }
}
