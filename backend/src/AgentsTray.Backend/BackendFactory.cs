using AgentsTray.Backend.Api;
using AgentsTray.Backend.Demo;
using AgentsTray.Backend.Folders;
using AgentsTray.Backend.Ide;
using AgentsTray.Backend.Launch;
using AgentsTray.Backend.Machines;
using AgentsTray.Backend.Runners;
using AgentsTray.Backend.Sessions;
using AgentsTray.Backend.State;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.FolderSync.Copies;
using AgentsTray.Core.Services.FolderSync.Git;
using AgentsTray.Core.Services.Installations;
using AgentsTray.Core.Services.Installations.Feeds;
using AgentsTray.Core.Services.Installations.Models;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Launch.Apps;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Core.Services.Launch.Terminals;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Remote;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Core.Services.Remote.Ssh;
using AgentsTray.Core.Services.ServerSessions;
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
using AgentsTray.Domain.Processes;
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
            new ProcessLauncher(options.Os, loggers.CreateLogger<ProcessLauncher>(), options.StartProcess),
            loggers.CreateLogger<LaunchService>(), launchApps, ideHelpers);
        var sessionSource = (ISessionSource?)demo ?? LiveSessions(options, agents, subscriptions, installations, state.Paths, loggers);
        var runners = new RunnerRegistry(ProcessInspectors.For(options.Os).ParentId);
        var runnerActions = new RunnerActions(runners, launches, () => state.Config.StopAction,
            loggers.CreateLogger<RunnerActions>());

        var launchWatch = new LaunchWatch(options.Os, TimeProvider.System, loggers.CreateLogger<LaunchWatch>());
        var remote = new RemoteService(state.Paths, options.Os, options.SshUserFiles, () => state.Config.Machines,
            new ProcessCommandRunner(KeyScanTimeout), options.CliPath,
            options.InstanceDir ?? Path.Combine(state.Paths.DataDir, BackendProtocol.InstanceFolder), loggers);
        // A server reaches no other machine; a screenshot run reaches none.
        var connector = new ServerConnector(remote, loggers);
        var links = server || demo is not null ? null : new MachineLinks(state, connector, options.Time, loggers);
        var router = new MachineRouter(() => state.Config.Machines, links);
        var commands = Commands(options, agents, settings, cli, server);
        // A server reaches no other machine; a screenshot run touches no file.
        var sshConfig = server || demo is not null
            ? null
            : new SshConfigSync(state, remote, loggers.CreateLogger<SshConfigSync>());
        var localName = demo is null ? Environment.MachineName : DemoData.MachineName;
        var setup = server || demo is not null ? null : ServerSetup(options, state, remote, connector, agents, loggers);
        var watch = setup is null
            ? null
            : new MachinesWatch(state, () => [ServerMachine.Local(localName), .. state.Config.Machines.Items]);
        var published = new MergedState(state, opened.Saved, links);
        var folderSync = links is null ? null : FolderSync(options, state, router, links, remote, loggers);
        var serverLaunches = links is null
            ? null
            : new ServerLaunches(router, links, state, launches, launchApps.Passes, launchWatch, folderSync!,
                loggers.CreateLogger<ServerLaunches>());
        var parts = new BackendParts(
            published,
            new MachinesApi(localName, () => state.Config.Machines, setup, watch, links),
            new SessionsApi(sessionSource, runners, runnerActions,
                new SessionStopper(options.Os, runnerActions, loggers.CreateLogger<SessionStopper>()), router, links,
                options.Time) { Servers = serverLaunches, Folders = folderSync },
            new SubscriptionsApi(subscriptions, router, () => published.Accounts),
            new SettingsApi(settings, router),
            new InstallationsApi(installations, router),
            server
                ? new ServerLaunchApi(commands, new ServerProjects(Host.HomeDirectory()))
                : new LaunchApi(launches, state.Paths.DataDir, launchWatch, router,
                    new ServerTerminals(router, remote, launches, cli, loggers.CreateLogger<ServerTerminals>()), commands,
                    serverLaunches, launchApps.Passes),
            state, opened.Saved, sessionSource, installations, runners, runnerActions, ideHelpers, launchWatch, remote,
            options.Mode, sshConfig, links, agents, cli, setup,
            server ? new ServerFoldersApi(ServerCopiesOf(state.Paths, loggers)) : new FoldersApi(folderSync), folderSync);
        return new LocalBackend(parts, loggers.CreateLogger<LocalBackend>());
    }

    /// <summary>
    ///     The folder mappings of a desktop's backend (docs/remote-agents/PLAN.md, Folders): Mutagen in the data folder, its
    ///     ssh through the tray's configuration (the CLI as the shim on Windows), the servers through the links.
    /// </summary>
    private static FolderSync FolderSync(BackendOptions options, AppState state, MachineRouter router, MachineLinks links,
        IRemoteService remote, ILoggerFactory loggers)
    {
        var host = new MutagenHost(state.Paths.MutagenDir, remote.ConfigFile, options.CliPath, options.Os,
            options.MutagenArchives, loggers);
        return new FolderSync(new FolderContext(state, router, links, host, state.Paths, options.Os, options.Time,
            loggers.CreateLogger<FolderSync>()));
    }

    /// <summary>A server's copies (its backend's side of the folder mappings): git there, no hooks, the copies' folder.</summary>
    private static ServerCopies ServerCopiesOf(Core.Paths.AppPaths paths, ILoggerFactory loggers)
    {
        var git = new GitRunner(GitExecutable.Find() ?? "git", Path.Combine(paths.FoldersDir, "no-hooks"),
            limit => new ProcessCommandRunner(limit), new Dictionary<string, string?>());
        return new ServerCopies(new ServerProjects(Host.HomeDirectory()), git, Path.Combine(paths.FoldersDir, "aside"),
            TimeProvider.System);
    }

    /// <summary>
    ///     Setting servers up (a desktop's backend only): the user's keys in <c>~/.ssh</c> (or the folder the options
    ///     name), this tray's archives, the install id in the data folder, the build every server part must be of.
    /// </summary>
    /// <summary>
    ///     What this machine's terminals would run (<c>launch.*Command</c>): a server's with its PATH (the tray's
    ///     <c>~/.local/bin</c> first, as its host set it), a desktop's with nothing added.
    /// </summary>
    private static MachineCommands Commands(BackendOptions options, IAgentsService agents, SettingsService settings,
        TrayCli cli, bool server)
    {
        var home = Host.HomeDirectory();
        IReadOnlyDictionary<string, string?> environment = server
            ? new Dictionary<string, string?> { ["PATH"] = Environment.GetEnvironmentVariable("PATH") }
            : ProcessStartSpec.NoEnvironment;
        return new MachineCommands(agents, () => settings.Config.Versions, cli, home,
            MachineCommands.UserEnvironmentOf(options.Os, home), environment);
    }

    private static ServerSetupService ServerSetup(BackendOptions options, AppState state, IRemoteService remote,
        IServerConnector connector, IAgentsService agents, ILoggerFactory loggers)
    {
        var logger = loggers.CreateLogger<ServerSetupService>();
        var keys = new PublicKeys(options.SshKeyFolder ?? Path.Combine(Host.HomeDirectory(), ".ssh"));
        var context = new SetupContext(remote, new SshProcessRunner(logger, options.SetupEnvironment),
            new MachineStore(state, loggers.CreateLogger<MachineStore>()),
            new ServerVerifier(connector),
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
