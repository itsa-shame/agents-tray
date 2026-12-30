using System.Runtime.InteropServices;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.FolderSync.Copies;
using AgentsToolkit.Core.Services.FolderSync.Git;
using AgentsToolkit.Core.Services.Installations;
using AgentsToolkit.Core.Services.Installations.Feeds;
using AgentsToolkit.Core.Services.Installations.Freeze;
using AgentsToolkit.Core.Services.Launch;
using AgentsToolkit.Core.Services.Launch.Commands;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Launch.Run;
using AgentsToolkit.Core.Services.Memory;
using AgentsToolkit.Core.Services.Memory.Client;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.ServerSessions;
using AgentsToolkit.Core.Services.Sessions;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Subscriptions;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.MachineHost.Launch;
using AgentsToolkit.MachineHost.Runners;
using AgentsToolkit.MachineHost.Sessions;
using AgentsToolkit.MachineHost.State;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>
///     One machine's side in a service collection: the state, Core's services over it, and the local side of the machine
///     contract (<see cref="IMachineHost" />), each made once. The host registers its <see cref="ILoggerFactory" /> and,
///     before this, what differs where it runs; what it left out gets the default here:
///     <list type="bullet">
///         <item><see cref="OpenedState" />: the saved state of the user's data folder;</item>
///         <item><see cref="IHttpText" />: the network (a server without OpenSSL: a refusal);</item>
///         <item><see cref="IInstallationService" /> and <see cref="ISessionSource" />: the machine's own (a screenshot
///         run: made-up ones);</item>
///         <item><see cref="IRunnerDesktop" />: none (a desktop: its launch service).</item>
///     </list>
///     How an agent's session opens (<see cref="SessionOpener" />) has no default: every host registers its own.
/// </summary>
public static class LocalMachineServices
{
    public static IServiceCollection AddLocalMachine(this IServiceCollection services, LocalMachineOptions options)
    {
        services.AddSingleton(options);
        services.TryAddSingleton(typeof(ILogger<>), typeof(Logger<>));
        services.TryAddSingleton(sp => OpenedState.OpenSaved(sp.GetRequiredService<ILogger<OpenedState>>()));
        services.TryAddSingleton(sp => sp.GetRequiredService<OpenedState>().State);
        services.TryAddSingleton<IAgentsService>(_ => AgentsService.Default());
        services.TryAddSingleton(_ => new TrayCli(options.Os, options.CliPath));

        services.TryAddSingleton<SettingsService>();
        services.TryAddSingleton<ISettingsService>(sp => sp.GetRequiredService<SettingsService>());
        services.TryAddSingleton<ISubscriptionsService>(sp => new SubscriptionsService(
            sp.GetRequiredService<IAgentsService>(), sp.GetRequiredService<AppState>(),
            sp.GetRequiredService<TrayCli>(),
            sp.GetRequiredService<ILogger<SubscriptionsService>>(),
            (agent, folder) =>
            {
                sp.GetRequiredService<IInstallationService>().FollowFreeze(agent, folder);
                // A copy may have brought another folder's entries of the shared memory, or dropped this one's.
                sp.GetService<IMemoryConnections>()?.Reconcile();
                sp.GetService<ToolsConnections>()?.Reconcile();
            }));
        services.TryAddSingleton<IHttpText, HttpText>();
        services.TryAddSingleton<IInstallationService>(sp =>
        {
            var state = sp.GetRequiredService<AppState>();
            return new InstallationService(sp.GetRequiredService<IAgentsService>(), state.Paths,
                () => state.Accounts.Accounts, sp.GetRequiredService<IHttpText>());
        });
        services.TryAddSingleton<ISessionsService>(sp => Sessions(sp, options.Os));
        services.TryAddSingleton<ISessionSource>(sp => new LiveSessionSource(sp.GetRequiredService<ISessionsService>(),
            new HistoryService(sp.GetRequiredService<ISessionsService>(), sp.GetRequiredService<ILogger<HistoryService>>())));

        services.TryAddSingleton(_ => new RunnerRegistry(ProcessInspectors.For(options.Os).ParentId));
        services.TryAddSingleton<IRunnerDesktop, NoRunnerDesktop>();
        services.TryAddSingleton(sp =>
        {
            var state = sp.GetRequiredService<AppState>();
            return new RunnerActions(sp.GetRequiredService<RunnerRegistry>(), sp.GetRequiredService<IRunnerDesktop>(),
                () => state.Config.StopAction, sp.GetRequiredService<ILogger<RunnerActions>>());
        });
        services.TryAddSingleton(sp => new SessionStopper(options.Os, sp.GetRequiredService<RunnerActions>(),
            sp.GetRequiredService<ILogger<SessionStopper>>()));
        services.TryAddSingleton(sp => Commands(sp, options));
        services.TryAddSingleton(sp => new Lazy<ServerCopies>(() => Copies(sp.GetRequiredService<AppState>().Paths)));

        services.TryAddSingleton<IMachineState, LocalMachineState>();
        services.TryAddSingleton(sp => new OpenedSessions(sp.GetRequiredService<IAgentsService>(),
            new PromptFiles(sp.GetRequiredService<AppState>().Paths), TimeProvider.System,
            sp.GetRequiredService<ILogger<OpenedSessions>>()));
        services.TryAddSingleton(sp => new HeadlessRuns(sp.GetRequiredService<IAgentsService>(),
            HeadlessPlan(sp, options.Os), ProcessInspectors.For(options.Os).ParentId, TimeProvider.System,
            sp.GetRequiredService<ILogger<HeadlessRuns>>()));

        services.TryAddSingleton<IMachineScans, LocalMachineScans>();
        services.TryAddSingleton<IMachineSessions, LocalMachineSessions>();
        services.TryAddSingleton<IMachineSubscriptions, LocalMachineSubscriptions>();
        services.TryAddSingleton<IMachineInstallations, LocalMachineInstallations>();
        services.TryAddSingleton<IMachineSettings, LocalMachineSettings>();
        services.TryAddSingleton<IMachineCommands, LocalMachineCommands>();
        services.TryAddSingleton<IMachineCopies, LocalMachineCopies>();
        // A server's folders follow its link to another computer's store; the computer that runs the store registers
        // its own connections before this.
        if (options.MemoryClient) services.TryAddSingleton(sp => ClientConnections(sp, options.Os));
        services.TryAddSingleton<IMachineMemory>(sp => new LocalMachineMemory(options,
            sp.GetRequiredService<AppState>(), options.MemoryClient ? sp.GetService<IMemoryConnections>() : null,
            Host.HomeDirectory(), sp.GetRequiredService<ILogger<LocalMachineMemory>>()));
        services.TryAddSingleton<IMachineToolkit>(sp => new LocalMachineToolkit(sp.GetRequiredService<AppState>(),
            sp.GetRequiredService<IAgentsService>(), sp.GetRequiredService<ISettingsService>(), options.Os));
        services.TryAddSingleton<IMachineLaunches>(sp => new LocalMachineLaunches(
            sp.GetRequiredService<OpenedSessions>(), sp.GetRequiredService<HeadlessRuns>(),
            sp.GetRequiredService<SessionOpener>(),
            () => options.AgentsMay(sp.GetRequiredService<AppState>().Config)));
        services.TryAddSingleton<IMachineHost, LocalMachineHost>();
        return services;
    }

    /// <summary>
    ///     The live files: the subscription folders follow the subscriptions as they change, and an agent the newest
    ///     install scan found counts as installed too.
    /// </summary>
    private static SessionsService Sessions(IServiceProvider services, HostOs os)
    {
        var agents = services.GetRequiredService<IAgentsService>();
        var installations = services.GetRequiredService<IInstallationService>();
        var sources = SessionSources.For(services.GetRequiredService<AppState>().Paths, os,
            services.GetRequiredService<ISubscriptionsService>().FoldersOf);
        return new SessionsService(agents, sources,
            agent => agents.Find(agent).FindExecutable() is not null || installations.Last?.For(agent).IsEmpty == false,
            services.GetRequiredService<ILogger<SessionsService>>());
    }

    /// <summary>
    ///     The shared memory's entries in a server's subscription folders: there while the server holds the link to the
    ///     store (<see cref="MemoryClientLink" />), whatever its own settings say, and following its subscriptions.
    /// </summary>
    private static IMemoryConnections ClientConnections(IServiceProvider services, HostOs os)
    {
        var state = services.GetRequiredService<AppState>();
        var files = MemoryRelease.For(os, RuntimeInformation.OSArchitecture) is { } archive
            ? new MemoryFiles(state.Paths.MemoryDir, archive)
            : null;
        var connections = new MemoryConnections(state, services.GetRequiredService<IAgentsService>(), files, os,
            services.GetRequiredService<ILogger<MemoryConnections>>(),
            () => files is not null && MemoryClientLink.Port(files) is not null);
        connections.Watch();
        return connections;
    }

    /// <summary>A headless run's launch: what the CLI's <c>run</c> would start for the request, with the settings in use.</summary>
    private static Func<LaunchRequest, ProcessStartSpec> HeadlessPlan(IServiceProvider services, HostOs os)
    {
        var state = services.GetRequiredService<AppState>();
        var planner = new RunPlanner(services.GetRequiredService<IAgentsService>(), state.Paths,
            UserEnvironments.For(os, Host.HomeDirectory()), services.GetRequiredService<ILogger<RunPlanner>>());
        return request =>
        {
            var config = request.ConfigId ??
                         state.Config.LaunchConfigs.For(request.Agent).ForSubscription(request.AccountId)?.Id;
            var run = new RunRequest(request.Agent, request.AccountId, null, request.Folder, false, config);
            return planner.Plan(run, LaunchSettings.From(run.Query, state.Config, state.Accounts));
        };
    }

    /// <summary>What this machine's terminals would run, with the variables the options name.</summary>
    private static MachineCommands Commands(IServiceProvider services, LocalMachineOptions options)
    {
        var state = services.GetRequiredService<AppState>();
        var home = Host.HomeDirectory();
        return new MachineCommands(services.GetRequiredService<IAgentsService>(), () => state.Config.Versions,
            services.GetRequiredService<TrayCli>(), home, MachineCommands.UserEnvironmentOf(options.Os, home),
            options.TerminalEnvironment);
    }

    /// <summary>The copies of another computer's folders: git here, no hooks, the copies' folder in the home folder.</summary>
    private static ServerCopies Copies(AppPaths paths)
    {
        var git = new GitRunner(GitExecutable.Find() ?? "git", Path.Combine(paths.FoldersDir, "no-hooks"),
            limit => new ProcessCommandRunner(limit), new Dictionary<string, string?>());
        return new ServerCopies(new ServerProjects(Host.HomeDirectory()), git, Path.Combine(paths.FoldersDir, "aside"),
            TimeProvider.System);
    }
}
