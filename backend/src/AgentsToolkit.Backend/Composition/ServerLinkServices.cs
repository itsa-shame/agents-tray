using AgentsToolkit.Backend.Folders;
using AgentsToolkit.Backend.Launch;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Backend.Memory;
using AgentsToolkit.Backend.Toolkit;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Launch;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Core.Services.Memory;
using AgentsToolkit.Core.Services.Memory.Browse;
using AgentsToolkit.Core.Services.Memory.Servers;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSetup;
using AgentsToolkit.Core.Services.ServerSetup.Archives;
using AgentsToolkit.Core.Services.ServerSetup.Flows;
using AgentsToolkit.Core.Services.ServerSetup.Keys;
using AgentsToolkit.Core.Services.ServerSetup.Records;
using AgentsToolkit.Core.Services.ServerSetup.Sessions;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Core.Services.Sessions;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Subscriptions;
using AgentsToolkit.Core.Services.Toolkit;
using AgentsToolkit.Core.Services.Toolkit.Files;
using AgentsToolkit.Core.Services.Toolkit.History;
using AgentsToolkit.Core.Services.Toolkit.Local;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Composition;

/// <summary>
///     What a backend has for its servers (docs/remote-agents/PLAN.md): the links to the stored ones, the tray's SSH
///     configuration, setting a server up, the folder mappings and the launches there. A screenshot run registers none
///     of it: it reaches no other machine and touches no file.
/// </summary>
internal static class ServerLinkServices
{
    /// <summary>How long ssh-keygen may take to make a pair.</summary>
    private static readonly TimeSpan KeyMakeTimeout = TimeSpan.FromSeconds(30);

    /// <summary>How long a shared memory store that ended by itself is left before it is started again.</summary>
    private static readonly TimeSpan MemoryRestartDelay = TimeSpan.FromSeconds(5);

    public static void AddServerLinks(this IServiceCollection services, BackendOptions options)
    {
        services.AddSingleton(sp => new MemoryServersFile(
            Path.Combine(sp.GetRequiredService<AppState>().Paths.MemoryDir, MemoryServersFile.FileName)));
        services.AddSingleton(sp => new ServerAccess(
            Path.Combine(sp.GetRequiredService<AppState>().Paths.DataDir, "server-access.json"), options.Time,
            sp.GetRequiredService<ILogger<ServerAccess>>()));
        services.AddSingleton<ServerAccessDesk>();
        services.AddSingleton(sp => new MemoryForwards(sp.GetRequiredService<AppState>(),
            StoreFiles(sp.GetRequiredService<AppState>()), sp.GetRequiredService<MemoryServersFile>(),
            sp.GetRequiredService<ServerAccess>()));
        // Each link is made with the port its relay forwards to this computer's shared memory store, if any.
        services.AddSingleton<IServerConnector>(sp => new ServerConnector(sp.GetRequiredService<IRemoteService>(),
            sp.GetRequiredService<ILoggerFactory>(), server => sp.GetRequiredService<MemoryForwards>().For(server.Id)));
        services.AddSingleton(sp => new MachineLinks(sp.GetRequiredService<AppState>(),
            sp.GetRequiredService<IServerConnector>(), options.Time, sp.GetRequiredService<ILoggerFactory>()));
        services.AddSingleton<SshConfigSync>();
        services.AddSingleton(sp => Setup(sp, options));
        services.AddSingleton(sp =>
        {
            var state = sp.GetRequiredService<AppState>();
            return new MachinesWatch(state,
                () => [ServerMachine.Local(Environment.MachineName), .. state.Config.Machines.Items]);
        });
        services.AddSingleton(sp => Folders(sp, options));
        services.AddSingleton<IMemoryConnections>(sp => Connections(sp, options));
        services.AddSingleton(sp => new ToolsConnections(sp.GetRequiredService<AppState>(),
            sp.GetRequiredService<IAgentsService>(), options.CliPath, sp.GetRequiredService<ILogger<ToolsConnections>>()));
        services.AddSingleton(sp => Memory(sp, options));
        services.AddSingleton(sp => Toolkit(sp, options));
        services.AddSingleton(sp => MemoryOfServers(sp, options));
        services.AddSingleton(sp => new MemoryImports(sp.GetRequiredService<MemoryHost>(),
            StoreFiles(sp.GetRequiredService<AppState>()), sp.GetRequiredService<IAgentsService>(),
            sp.GetRequiredService<ISubscriptionsService>(), sp.GetRequiredService<ILogger<MemoryImports>>()));
        services.AddSingleton(sp => new MemoryPages(sp.GetRequiredService<MemoryHost>(),
            new MemoryWriteJournal(sp.GetRequiredService<AppState>().Paths.MemoryDir),
            sp.GetRequiredService<ISessionsService>(), sp.GetRequiredService<MemoryServersFile>(),
            sp.GetRequiredService<ILogger<MemoryPages>>()));
        services.AddSingleton<ServerAgentSessions>();
        services.AddSingleton(sp => new ServerLaunches(sp.GetRequiredService<MachineRouter>(),
            sp.GetRequiredService<MachineLinks>(), sp.GetRequiredService<AppState>(),
            sp.GetRequiredService<ILaunchService>(), sp.GetRequiredService<IdeLaunchPasses>(),
            sp.GetRequiredService<LaunchWatch>(), sp.GetRequiredService<FolderSync>(),
            sp.GetRequiredService<ILogger<ServerLaunches>>(), sp.GetRequiredService<ServerAccessDesk>()));
    }

    /// <summary>
    ///     Setting servers up: the user's keys in <c>~/.ssh</c> (or the folder the options name), this tray's archives, the
    ///     install id in the data folder, the build every server part must be of.
    /// </summary>
    private static ServerSetupService Setup(IServiceProvider services, BackendOptions options)
    {
        var state = services.GetRequiredService<AppState>();
        var agents = services.GetRequiredService<IAgentsService>();
        var logger = services.GetRequiredService<ILogger<ServerSetupService>>();
        var keys = new PublicKeys(options.SshKeyFolder ?? Path.Combine(Host.HomeDirectory(), ".ssh"));
        var context = new SetupContext(services.GetRequiredService<IRemoteService>(),
            new SshProcessRunner(logger, options.SetupEnvironment),
            new MachineStore(state, services.GetRequiredService<ILogger<MachineStore>>()),
            new ServerVerifier(services.GetRequiredService<IServerConnector>()),
            new ServerArchives(options.ServerArchives, BackendBuild.Current.Split('+')[0]),
            new InstallId(state.Paths.InstallIdFile, logger), BackendBuild.Current,
            kind => agents.Find(kind).Installation.Installer, new SetupSessions(TimeProvider.System), logger);
        return new ServerSetupService(context, keys,
            new KeyMaker(keys, new ProcessCommandRunner(KeyMakeTimeout), () => SshExecutable.Find("ssh-keygen")));
    }

    /// <summary>
    ///     The shared toolkit (docs/shared-toolkit/PLAN.md): its files in the data folder, its passes over this
    ///     computer's folders and the linked servers'.
    /// </summary>
    private static ToolkitHost Toolkit(IServiceProvider services, BackendOptions options)
    {
        var state = services.GetRequiredService<AppState>();
        var loggers = services.GetRequiredService<ILoggerFactory>();
        var journal = new ToolkitJournal(state.Paths.ToolkitHistoryDir, options.Time,
            folderId => ToolkitLabels.Of(state, folderId));
        var sync = new ToolkitSync(new ToolkitFiles(state.Paths.ToolkitDir), options.Time,
            loggers.CreateLogger<ToolkitSync>(), journal);
        var installId = new InstallId(state.Paths.InstallIdFile, loggers.CreateLogger<InstallId>());
        var servers = new ServerToolkitFolders(services.GetRequiredService<MachineLinks>(), () => installId.Value,
            services.GetRequiredService<ServerAccess>(),
            loggers.CreateLogger<ServerToolkitFolders>());
        return new ToolkitHost(state, services.GetRequiredService<ISettingsService>(),
            new ToolkitFolders(state, services.GetRequiredService<IAgentsService>(), options.Os), sync, options.Time,
            loggers.CreateLogger<ToolkitHost>(), servers);
    }

    /// <summary>
    ///     The shared memory (docs/shared-memory/PLAN.md): the store in the data folder, run while the setting is on.
    /// </summary>
    private static MemoryHost Memory(IServiceProvider services, BackendOptions options)
    {
        var state = services.GetRequiredService<AppState>();
        var loggers = services.GetRequiredService<ILoggerFactory>();
        var store = new MemoryStore(state.Paths.MemoryDir, MemoryRelease.ForThisComputer(), options.Os,
            options.MemoryArchives, loggers);
        return new MemoryHost(store, services.GetRequiredService<ISettingsService>(), MemoryRestartDelay,
            loggers.CreateLogger<MemoryHost>(), services.GetRequiredService<IMemoryConnections>());
    }

    /// <summary>The store's entries in the folders of this computer's subscriptions (decision 5).</summary>
    private static MemoryConnections Connections(IServiceProvider services, BackendOptions options)
    {
        var state = services.GetRequiredService<AppState>();
        return new MemoryConnections(state, services.GetRequiredService<IAgentsService>(), StoreFiles(state),
            options.Os, services.GetRequiredService<ILogger<MemoryConnections>>(), cli: options.CliPath);
    }

    /// <summary>
    ///     The servers' part of the shared memory (stage M3): followed through their links, the store's state here and
    ///     the folder mappings.
    /// </summary>
    private static MemoryServers MemoryOfServers(IServiceProvider services, BackendOptions options)
    {
        var state = services.GetRequiredService<AppState>();
        var folders = services.GetRequiredService<FolderSync>();
        var logger = services.GetRequiredService<ILogger<MemoryServers>>();
        var servers = new MemoryServers(services.GetRequiredService<MemoryHost>(),
            services.GetRequiredService<MachineLinks>(), services.GetRequiredService<MemoryForwards>(),
            services.GetRequiredService<MemoryServersFile>(), StoreFiles(state),
            services.GetRequiredService<IRemoteService>(), new SshProcessRunner(logger, options.SetupEnvironment),
            () => folders.States, options.MemoryArchives,
            services.GetRequiredService<ServerAccess>(), logger);
        folders.Changed += (_, _) => servers.FoldersChanged();
        return servers;
    }

    /// <summary>The store's files on this computer; null where the store has no build for it.</summary>
    private static MemoryFiles? StoreFiles(AppState state)
    {
        return MemoryRelease.ForThisComputer() is { } archive ? new MemoryFiles(state.Paths.MemoryDir, archive) : null;
    }

    /// <summary>
    ///     The folder mappings (docs/remote-agents/PLAN.md, Folders): Mutagen in the data folder, its ssh through the tray's
    ///     configuration (the CLI as the shim on Windows), the servers through the links.
    /// </summary>
    private static FolderSync Folders(IServiceProvider services, BackendOptions options)
    {
        var state = services.GetRequiredService<AppState>();
        var loggers = services.GetRequiredService<ILoggerFactory>();
        var host = new MutagenHost(state.Paths.MutagenDir, services.GetRequiredService<IRemoteService>().ConfigFile,
            options.CliPath, options.Os, options.MutagenArchives, loggers);
        return new FolderSync(new FolderContext(state, services.GetRequiredService<MachineRouter>(),
            services.GetRequiredService<MachineLinks>(), host,
            new FolderMarks(Path.Combine(state.Paths.FoldersDir, "marks.json"), loggers.CreateLogger<FolderMarks>()),
            state.Paths, options.Os, options.Time, loggers.CreateLogger<FolderSync>()));
    }
}
