using AgentsTray.Backend.Api;
using AgentsTray.Backend.Demo;
using AgentsTray.Backend.Ide;
using AgentsTray.Backend.Launch;
using AgentsTray.Backend.Machines;
using AgentsTray.Backend.Runners;
using AgentsTray.Backend.Sessions;
using AgentsTray.Backend.State;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations;
using AgentsTray.Core.Services.Installations.Feeds;
using AgentsTray.Core.Services.Installations.Models;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Launch.Apps;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Core.Services.Launch.Terminals;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Remote;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Core.Services.Remote.Ssh;
using AgentsTray.Core.Services.ServerSetup;
using AgentsTray.Core.Services.ServerSetup.Archives;
using AgentsTray.Core.Services.ServerSetup.Flows;
using AgentsTray.Core.Services.ServerSetup.Keys;
using AgentsTray.Core.Services.ServerSetup.Records;
using AgentsTray.Core.Services.ServerSetup.Sessions;
using AgentsTray.Core.Services.ServerSetup.Steps;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Core.Services.Sessions;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Core.Services.Sessions.Processes;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Core.Services.Subscriptions.Protection;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;
using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend;

/// <summary>
///     Wires a backend: the state (the saved one, or a screenshot run's made-up one), Core's services over it, the APIs
///     over them. One backend per process. A server's (<see cref="BackendMode.Server" />) keeps its token key in a file,
///     refuses the desktop parts, and refuses what needs OpenSSL while it is missing.
/// </summary>
public static class BackendFactory
{
    /// <summary>A VS Code build's --install-extension starts the build's Node first: give it time.</summary>
    private static readonly TimeSpan HelperInstallTimeout = TimeSpan.FromSeconds(90);

    /// <summary>How long a host-key read's ssh may take, its connect timeout included.</summary>
    private static readonly TimeSpan KeyScanTimeout = TimeSpan.FromSeconds(15);

    /// <summary>How long ssh-keygen may take to make a pair.</summary>
    private static readonly TimeSpan KeyMakeTimeout = TimeSpan.FromSeconds(30);

    public static LocalBackend Open(BackendOptions options, ILoggerFactory loggers)
    {
        var server = options.Mode == BackendMode.Server;
        var demo = options.Demo ? new DemoData(options.Os, DateTimeOffset.UtcNow) : null;
        var opened = demo is null
            ? OpenedState.OpenSaved(loggers.CreateLogger<OpenedState>(), options.DataDir)
            : new OpenedState(demo.State(Language.En), false);
        var state = opened.State;
        var agents = AgentsService.Default();
        var cli = new TrayCli(options.Os, options.CliPath);

        var settings = new SettingsService(state, loggers.CreateLogger<SettingsService>());
        Func<ITokenProtector> protector = !options.HasOpenSsl ? () => new RefusingTokenProtector(OpenSsl.MissingMessage)
            : server ? () => TokenProtectors.ForServer(state.Paths)
            : TokenProtectors.ForCurrentHost;
        var subscriptions = new SubscriptionsService(agents, state, protector, cli,
            loggers.CreateLogger<SubscriptionsService>());
        var installations = demo is null
            ? (IInstallationService)new InstallationService(agents, state.Paths, () => state.Accounts.Accounts,
                options.HasOpenSsl ? new HttpText() : new RefusingHttpText(OpenSsl.MissingMessage))
            : new DemoInstallationService(agents, options.Os, DemoVersions.Snapshot(options.Os, demo.Home),
                agent => DemoVersions.Feed(agent, DateTimeOffset.UtcNow),
                DemoVersions.Environment(options.Os, demo.Home) with { AgyBackups = state.Paths.AgyBackupsDir });
        var launchApps = new LaunchApps(
            new LaunchAppScanner(options.Os, Machine.Current, () => LinuxTerminals.Current(settings.Config.TerminalApp)),
            new IdeLaunchPasses(state.Paths),
            new IdeHelperInstaller(options.Os, new ProcessCommandRunner(HelperInstallTimeout), options.IdePlugins,
                loggers.CreateLogger<IdeHelperInstaller>()),
            demo is null ? null : () => DemoLaunchApps.For(options.Os, demo.Home));
        var ideHelpers = new IdeHelperHub(options.Os, IdeLaunchPasses.PickUpTime, loggers.CreateLogger<IdeHelperHub>());
        var launches = new LaunchService(agents, settings, cli,
            new ProcessLauncher(options.Os, loggers.CreateLogger<ProcessLauncher>()),
            loggers.CreateLogger<LaunchService>(), launchApps, ideHelpers);
        var sessionSource = (ISessionSource?)demo ?? LiveSessions(options, agents, subscriptions, installations, state.Paths, loggers);
        var runners = new RunnerRegistry(ProcessInspectors.For(options.Os).ParentId);
        var runnerActions = new RunnerActions(runners, launches, () => state.Config.StopAction,
            loggers.CreateLogger<RunnerActions>());

        var launchWatch = new LaunchWatch(options.Os, TimeProvider.System, loggers.CreateLogger<LaunchWatch>());
        var machines = new MachineGuard(() => state.Config.Machines);
        var remote = new RemoteService(state.Paths, options.Os, options.SshUserFiles, () => state.Config.Machines,
            new ProcessCommandRunner(KeyScanTimeout), options.CliPath,
            options.InstanceDir ?? Path.Combine(state.Paths.DataDir, BackendProtocol.InstanceFolder), loggers);
        // A server reaches no other machine; a screenshot run touches no file.
        var sshConfig = server || demo is not null
            ? null
            : new SshConfigSync(state, remote, loggers.CreateLogger<SshConfigSync>());
        var localName = demo is null ? Environment.MachineName : DemoData.MachineName;
        var setup = server || demo is not null ? null : ServerSetup(options, state, remote, agents, loggers);
        var watch = setup is null
            ? null
            : new MachinesWatch(state, () => [ServerMachine.Local(localName), .. state.Config.Machines.Items]);
        var parts = new BackendParts(
            new BackendState(state, opened.Saved),
            new MachinesApi(localName, () => state.Config.Machines, setup, watch),
            new SessionsApi(sessionSource, runnerActions,
                new SessionStopper(options.Os, runnerActions, loggers.CreateLogger<SessionStopper>()), machines),
            new SubscriptionsApi(subscriptions, machines),
            new SettingsApi(settings, machines),
            new InstallationsApi(installations, machines),
            server ? new ServerLaunchApi() : new LaunchApi(launches, state.Paths.DataDir, launchWatch, machines),
            state, opened.Saved, sessionSource, installations, runners, runnerActions, ideHelpers, launchWatch, remote,
            options.Mode, sshConfig);
        return new LocalBackend(parts, loggers.CreateLogger<LocalBackend>());
    }

    /// <summary>
    ///     Setting servers up (a desktop's backend only): the user's keys in <c>~/.ssh</c> (or the folder the options
    ///     name), this tray's archives, the install id in the data folder, the build every server part must be of.
    /// </summary>
    private static ServerSetupService ServerSetup(BackendOptions options, AppState state, IRemoteService remote,
        IAgentsService agents, ILoggerFactory loggers)
    {
        var logger = loggers.CreateLogger<ServerSetupService>();
        var keys = new PublicKeys(options.SshKeyFolder ?? Path.Combine(Host.HomeDirectory(), ".ssh"));
        var context = new SetupContext(remote, new SshProcessRunner(logger, options.SetupEnvironment),
            new MachineStore(state, loggers.CreateLogger<MachineStore>()),
            new ServerVerifier(new ServerConnector(remote, loggers)),
            new ServerArchives(options.ServerArchives, BackendBuild.Current.Split('+')[0]),
            new InstallId(state.Paths.InstallIdFile, logger), BackendBuild.Current,
            kind => agents.Find(kind).Installation.Installer, new SetupSessions(TimeProvider.System), logger);
        return new ServerSetupService(context, keys,
            new KeyMaker(keys, new ProcessCommandRunner(KeyMakeTimeout), () => SshExecutable.Find("ssh-keygen")));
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
