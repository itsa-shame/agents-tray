using AgentsTray.Backend.Browsers;
using AgentsTray.Backend.Demo;
using AgentsTray.Backend.Folders;
using AgentsTray.Backend.Ide;
using AgentsTray.Backend.Installations;
using AgentsTray.Backend.Launch;
using AgentsTray.Backend.Machines;
using AgentsTray.Backend.Memory;
using AgentsTray.Backend.Sessions;
using AgentsTray.Backend.Settings;
using AgentsTray.Backend.State;
using AgentsTray.Backend.Subscriptions;
using AgentsTray.Backend.Toolkit;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Browsers;
using AgentsTray.Core.Services.Installations.Freeze;
using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Launch.Apps;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Launch.Run;
using AgentsTray.Core.Services.Launch.Terminals;
using AgentsTray.Core.Services.Remote;
using AgentsTray.Core.Services.ServerSetup;
using AgentsTray.Core.Services.Sessions.Processes;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;
using AgentsTray.MachineHost.Hosting;
using AgentsTray.MachineHost.Local;
using AgentsTray.MachineHost.Runners;
using AgentsTray.MachineHost.Sessions;
using AgentsTray.MachineHost.State;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend.Composition;

/// <summary>
///     The backend in a service collection, each part made once: this computer's machine
///     (<see cref="LocalMachineServices" />), the launch service and what it opens terminals with, the SSH layer, the
///     published state and one API class per API of the protocol. The links to servers, setting one up and the folder
///     mappings come with <see cref="ServerLinkServices" />; a screenshot run has <see cref="DemoServices" /> instead and
///     none of those, so what an API takes of them is null there.
/// </summary>
internal static class BackendServices
{
    /// <summary>A VS Code build's --install-extension starts the build's Node first: give it time.</summary>
    private static readonly TimeSpan HelperInstallTimeout = TimeSpan.FromSeconds(90);

    /// <summary>How long a host-key read's ssh may take, its connect timeout included.</summary>
    private static readonly TimeSpan KeyScanTimeout = TimeSpan.FromSeconds(15);

    public static IServiceCollection AddBackend(this IServiceCollection services, BackendOptions options,
        ILoggerFactory loggers)
    {
        services.AddSingleton(options);
        services.AddSingleton(loggers);
        if (options.Demo)
        {
            services.AddDemo(options);
        }
        else
        {
            services.AddSingleton(sp =>
                OpenedState.OpenSaved(sp.GetRequiredService<ILogger<OpenedState>>(), options.DataDir));
            services.AddServerLinks(options);
        }

        // A runner's window and IDE are the launch service's here.
        services.AddSingleton<IRunnerDesktop>(sp => sp.GetRequiredService<ILaunchService>());
        // A test's scratch agent folders, before the machine's own default (the user's).
        if (options.Agents is { } agents) services.AddSingleton(agents);
        services.AddLocalMachine(new LocalMachineOptions(options.Os, options.CliPath));
        services.AddLaunch(options);
        services.AddSingleton<IRemoteService>(sp =>
        {
            var state = sp.GetRequiredService<AppState>();
            return new RemoteService(state.Paths, options.Os, options.SshUserFiles, () => state.Config.Machines,
                new ProcessCommandRunner(KeyScanTimeout), options.CliPath,
                options.InstanceDir ?? Path.Combine(state.Paths.DataDir, BackendProtocol.InstanceFolder),
                sp.GetRequiredService<ILoggerFactory>());
        });
        services.AddSingleton(sp =>
        {
            var state = sp.GetRequiredService<AppState>();
            return new MachineRouter(() => state.Config.Machines, sp.GetService<MachineLinks>());
        });
        services.AddSingleton<MachineHosts>();
        services.AddSingleton(sp => new MergedState(sp.GetRequiredService<AppState>(),
            sp.GetRequiredService<OpenedState>().Saved, sp.GetService<MachineLinks>()));
        services.AddSingleton<IBackendState>(sp => sp.GetRequiredService<MergedState>());
        services.AddApis(options);
        // The client protocol's methods: every endpoint class of this assembly (Subscriptions/Endpoints and the like).
        services.AddRpcEndpoints(typeof(BackendServices).Assembly);
        return services;
    }

    /// <summary>The launch service with the launch methods it finds, the IDE helpers and the watch of started launches.</summary>
    private static void AddLaunch(this IServiceCollection services, BackendOptions options)
    {
        services.AddSingleton(sp => new IdeLaunchPasses(sp.GetRequiredService<AppState>().Paths));
        services.AddSingleton(sp =>
        {
            var settings = sp.GetRequiredService<ISettingsService>();
            var demo = sp.GetService<DemoData>();
            return new LaunchApps(
                new LaunchAppScanner(options.Os, Machine.Current,
                    () => LinuxTerminals.Current(settings.Config.TerminalApp)),
                sp.GetRequiredService<IdeLaunchPasses>(),
                new IdeHelperInstaller(options.Os, new ProcessCommandRunner(HelperInstallTimeout), options.IdePlugins,
                    sp.GetRequiredService<ILogger<IdeHelperInstaller>>()),
                demo is null ? null : () => DemoLaunchApps.For(options.Os, demo.Home));
        });
        services.AddSingleton(sp => new IdeHelperHub(options.Os, IdeLaunchPasses.PickUpTime,
            sp.GetRequiredService<ILogger<IdeHelperHub>>()));
        services.AddSingleton<ILaunchService>(sp => new LaunchService(sp.GetRequiredService<IAgentsService>(),
            sp.GetRequiredService<ISettingsService>(), sp.GetRequiredService<TrayCli>(),
            new ProcessLauncher(options.Os, sp.GetRequiredService<ILogger<ProcessLauncher>>(), options.StartProcess),
            sp.GetRequiredService<ILogger<LaunchService>>(), sp.GetRequiredService<LaunchApps>(),
            sp.GetRequiredService<IdeHelperHub>()));
        services.AddSingleton(sp => new LaunchWatch(options.Os, TimeProvider.System,
            sp.GetRequiredService<ILogger<LaunchWatch>>()));
        services.AddSingleton(sp => new OpenedSessions(sp.GetRequiredService<IAgentsService>(),
            new PromptFiles(sp.GetRequiredService<AppState>().Paths), TimeProvider.System,
            sp.GetRequiredService<ILogger<OpenedSessions>>()));
        services.AddSingleton(sp => new HeadlessRuns(sp.GetRequiredService<IAgentsService>(), HeadlessPlan(sp, options.Os),
            ProcessInspectors.For(options.Os).ParentId, TimeProvider.System,
            sp.GetRequiredService<ILogger<HeadlessRuns>>()));
        services.AddSingleton<ServerTerminals>();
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

    /// <summary>One class per API of the protocol; what only a backend with servers has is null in a screenshot run.</summary>
    private static void AddApis(this IServiceCollection services, BackendOptions options)
    {
        var localName = options.Demo ? DemoData.MachineName : Environment.MachineName;
        services.AddSingleton<IMachinesApi>(sp =>
        {
            var state = sp.GetRequiredService<AppState>();
            var memory = sp.GetService<MemoryServers>();
            var api = new MachinesApi(localName, () => state.Config.Machines, sp.GetService<ServerSetupService>(),
                sp.GetService<MachinesWatch>(), sp.GetService<MachineLinks>(), memory is null ? null : memory.StateOf);
            // A server's part of the shared memory is part of what the list says about it.
            if (memory is not null) memory.Changed += (_, _) => api.Tell();
            return api;
        });
        services.AddSingleton<ISessionsApi>(sp => new SessionsApi(sp.GetRequiredService<ISessionSource>(),
            sp.GetRequiredService<RunnerRegistry>(), sp.GetRequiredService<RunnerActions>(),
            sp.GetRequiredService<MachineHosts>(), sp.GetRequiredService<MachineRouter>(),
            sp.GetService<MachineLinks>(), options.Time, sp.GetService<ServerLaunches>(), sp.GetService<FolderSync>()));
        services.AddSingleton<ISubscriptionsApi>(sp =>
        {
            var published = sp.GetRequiredService<MergedState>();
            return new SubscriptionsApi(sp.GetRequiredService<MachineHosts>(),
                sp.GetRequiredService<ISubscriptionsService>(), sp.GetRequiredService<MachineRouter>(),
                () => published.Accounts, sp.GetService<ToolkitHost>());
        });
        services.AddSingleton<ISettingsApi, SettingsApi>();
        services.AddSingleton<IInstallationsApi, InstallationsApi>();
        services.AddSingleton<ILaunchApi>(sp => new LaunchApi(sp.GetRequiredService<ILaunchService>(),
            sp.GetRequiredService<AppState>().Paths.DataDir, sp.GetRequiredService<LaunchWatch>(),
            sp.GetRequiredService<MachineRouter>(), sp.GetRequiredService<ServerTerminals>(),
            sp.GetService<ServerLaunches>(), sp.GetRequiredService<IdeLaunchPasses>(),
            sp.GetRequiredService<OpenedSessions>(), sp.GetRequiredService<HeadlessRuns>(),
            () => sp.GetRequiredService<AppState>().Config.AgentSessions));
        services.AddSingleton<IFoldersApi>(sp => new FoldersApi(sp.GetService<FolderSync>()));
        services.AddSingleton<IBrowsersService>(sp => new BrowsersService(options.Os, Machine.Current,
            new ProcessLauncher(options.Os, sp.GetRequiredService<ILogger<ProcessLauncher>>(), options.StartProcess),
            sp.GetRequiredService<ILogger<BrowsersService>>(), Environment.GetEnvironmentVariable("PATH"),
            Machine.Current.ReadsRegistry ? Environment.GetEnvironmentVariable("ProgramFiles(x86)") : null,
            Environment.GetEnvironmentVariable("XDG_CONFIG_HOME")));
        services.AddSingleton<IBrowsersApi, BrowsersApi>();
        services.AddSingleton<IMemoryApi>(sp => new MemoryApi(sp.GetService<MemoryHost>(), sp.GetService<MemoryImports>(),
            sp.GetService<MemoryServers>(), sp.GetService<MemoryPages>()));
        services.AddSingleton<IToolkitApi>(sp => new ToolkitApi(sp.GetService<ToolkitHost>()));
    }
}
