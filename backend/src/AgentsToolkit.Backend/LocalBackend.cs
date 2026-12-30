using AgentsToolkit.Backend.Folders;
using AgentsToolkit.Backend.Ide;
using AgentsToolkit.Backend.Launch;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Installations;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.ServerSetup;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Subscriptions;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.MachineHost;
using AgentsToolkit.MachineHost.Launch;
using AgentsToolkit.MachineHost.Runners;
using AgentsToolkit.MachineHost.Sessions;
using AgentsToolkit.MachineHost.State;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend;

/// <summary>
///     The backend in one object, the root of its service provider (<see cref="BackendFactory" />,
///     <see cref="Composition.BackendServices" />): the state it publishes and its APIs, the work
///     it does once at its start, the links to the servers (from its first client on, until it is disposed), and the
///     answer to the CLI's question about a launch.
/// </summary>
public sealed class LocalBackend : IBackend, IAsyncDisposable
{
    public IBackendState State { get; }

    public IMachinesApi Machines { get; }

    public ISessionsApi Sessions { get; }

    public ISubscriptionsApi Subscriptions { get; }

    public ISettingsApi Settings { get; }

    public IInstallationsApi Installations { get; }

    public ILaunchApi Launch { get; }

    public IFoldersApi Folders { get; }

    public IBrowsersApi Browsers { get; }

    public IMemoryApi Memory { get; }

    public IToolkitApi Toolkit { get; }

    /// <summary>This computer as a machine (<see cref="IMachineHost" />): what its side of the machine contract answers.</summary>
    internal IMachineHost LocalMachine { get; }

    /// <summary>The runners attached to the backend's channel (<see cref="Rpc.BackendServer" /> keeps it).</summary>
    internal RunnerRegistry Runners { get; }

    /// <summary>What the backend does for and with its runners (a run's end: <see cref="Rpc.BackendServer" />).</summary>
    internal RunnerActions RunnerActions { get; }

    internal IdeHelperHub IdeHelpers { get; }

    /// <summary>The launches the clients wait on until their agent opened (runners settle them).</summary>
    internal LaunchWatch LaunchWatch { get; }

    /// <summary>The sessions agents opened, whose prompts wait for their runners.</summary>
    internal OpenedSessions OpenedSessions { get; }

    /// <summary>The SSH layer: the tray's SSH configuration, relays to servers, the setup runs' passwords for askpass.</summary>
    internal IRemoteService Remote { get; }

    /// <summary>The client protocol's methods: the endpoint classes of this assembly, by name.</summary>
    public RpcEndpoints Endpoints { get; }

    /// <summary>
    ///     When the last headless run, setup, update or clean ended (<see cref="DateTime.MinValue" /> before any, and where none can run);
    ///     null while one goes on.
    /// </summary>
    public DateTime? WorkIdleSince =>
        _headless.IdleSince is { } headless && (_setup is null ? DateTime.MinValue : _setup.IdleSince) is { } setup
            ? headless > setup ? headless : setup
            : null;

    /// <summary>What the servers may have of this computer's; null where there are no servers.</summary>
    internal ServerAccess? ServerAccess { get; }

    private readonly Folders.FolderSync? _folderSync;
    private readonly HeadlessRuns _headless;
    private readonly IInstallationService _installations;
    private readonly MachineLinks? _links;
    private readonly ILogger<LocalBackend> _logger;
    private readonly Memory.MemoryHost? _memory;
    private readonly Memory.MemoryServers? _memoryServers;
    private readonly Toolkit.ToolkitHost? _toolkit;
    private readonly ServerAgentSessions? _serverSessions;
    private readonly ToolsConnections? _tools;
    private int _memoryServersStarted;
    private readonly ServiceProvider _services;
    private readonly ISessionSource _sessions;
    private readonly ServerSetupService? _setup;
    private readonly ISubscriptionsService _subscriptions;
    private readonly SshConfigSync? _sshConfig;

    /// <param name="services">The backend's parts, each made once; this backend owns the provider.</param>
    internal LocalBackend(ServiceProvider services)
    {
        _services = services;
        State = services.GetRequiredService<IBackendState>();
        Machines = services.GetRequiredService<IMachinesApi>();
        Sessions = services.GetRequiredService<ISessionsApi>();
        Subscriptions = services.GetRequiredService<ISubscriptionsApi>();
        Settings = services.GetRequiredService<ISettingsApi>();
        Installations = services.GetRequiredService<IInstallationsApi>();
        Launch = services.GetRequiredService<ILaunchApi>();
        Folders = services.GetRequiredService<IFoldersApi>();
        Browsers = services.GetRequiredService<IBrowsersApi>();
        Memory = services.GetRequiredService<IMemoryApi>();
        Toolkit = services.GetRequiredService<IToolkitApi>();
        LocalMachine = services.GetRequiredService<IMachineHost>();
        Runners = services.GetRequiredService<RunnerRegistry>();
        RunnerActions = services.GetRequiredService<RunnerActions>();
        IdeHelpers = services.GetRequiredService<IdeHelperHub>();
        LaunchWatch = services.GetRequiredService<LaunchWatch>();
        OpenedSessions = services.GetRequiredService<OpenedSessions>();
        _headless = services.GetRequiredService<HeadlessRuns>();
        Endpoints = services.GetRequiredService<RpcEndpoints>();
        Remote = services.GetRequiredService<IRemoteService>();
        _sessions = services.GetRequiredService<ISessionSource>();
        _installations = services.GetRequiredService<IInstallationService>();
        _subscriptions = services.GetRequiredService<ISubscriptionsService>();
        _logger = services.GetRequiredService<ILogger<LocalBackend>>();
        // Only a backend with servers has these (a screenshot run has none).
        _sshConfig = services.GetService<SshConfigSync>();
        _setup = services.GetService<ServerSetupService>();
        _links = services.GetService<MachineLinks>();
        _folderSync = services.GetService<Folders.FolderSync>();
        _memory = services.GetService<Memory.MemoryHost>();
        _memoryServers = services.GetService<Memory.MemoryServers>();
        _toolkit = services.GetService<Toolkit.ToolkitHost>();
        _tools = services.GetService<ToolsConnections>();
        _serverSessions = services.GetService<ServerAgentSessions>();
        ServerAccess = services.GetService<ServerAccess>();
    }

    /// <summary>
    ///     Every part let go, the last made first: the folder mappings' daemon stopped, then the links to the servers
    ///     closed.
    /// </summary>
    public ValueTask DisposeAsync()
    {
        return _services.DisposeAsync();
    }

    /// <summary>
    ///     A client said hello: the stored servers are connected from now on, the folder mappings synchronized (the
    ///     first time), and the shared memory's store started when it is enabled.
    /// </summary>
    public void ClientAttached()
    {
        _links?.Start();
        _folderSync?.Start();
        _memory?.Start();
        _toolkit?.Start();
        _tools?.Start();
        _serverSessions?.Start();
        if (Interlocked.Exchange(ref _memoryServersStarted, 1) == 0) _memoryServers?.Start();
    }

    /// <summary>
    ///     Off the caller's thread: prunes old status records and launch markers, logs the installs it finds, writes the
    ///     tray's SSH configuration.
    /// </summary>
    public void Start()
    {
        _ = Task.Run(Housekeeping);
        _ = Task.Run(LogInstalls);
        _ = Task.Run(_subscriptions.PrepareMissingFolders);
        _sshConfig?.Start();
    }

    private void Housekeeping()
    {
        try
        {
            _sessions.Housekeeping();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "housekeeping failed");
        }
    }

    private void LogInstalls()
    {
        try
        {
            foreach (var line in _installations.Snapshot().LogLines()) _logger.LogInformation("versions: {Line}", line);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "versions: the startup scan failed");
        }
    }
}
