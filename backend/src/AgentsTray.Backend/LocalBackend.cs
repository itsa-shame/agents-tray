using AgentsTray.Backend.Ide;
using AgentsTray.Backend.Launch;
using AgentsTray.Backend.Machines;
using AgentsTray.Backend.Runners;
using AgentsTray.Backend.Sessions;
using AgentsTray.Core.Services.ServerSetup;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Remote;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend;

/// <summary>
///     The backend in one object: the state it publishes and its APIs (made by <see cref="BackendFactory" />), the work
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

    /// <summary>The runners attached to the backend's channel (<see cref="Rpc.BackendServer" /> keeps it).</summary>
    internal RunnerRegistry Runners { get; }

    /// <summary>What the backend does for and with its runners (a run's end: <see cref="Rpc.BackendServer" />).</summary>
    internal RunnerActions RunnerActions { get; }

    internal IdeHelperHub IdeHelpers { get; }

    /// <summary>The launches the clients wait on until their agent opened (runners settle them).</summary>
    internal LaunchWatch LaunchWatch { get; }

    /// <summary>The SSH layer: the tray's SSH configuration, relays to servers, the setup runs' passwords for askpass.</summary>
    internal IRemoteService Remote { get; }

    /// <summary>A desktop's backend or a server's.</summary>
    public BackendMode Mode { get; }

    /// <summary>
    ///     When the last setup, update or clean ended (<see cref="DateTime.MinValue" /> before any, and where none can run);
    ///     null while one goes on.
    /// </summary>
    public DateTime? WorkIdleSince => _setup is { } setup ? setup.IdleSince : DateTime.MinValue;

    private readonly IAgentsService _agents;
    private readonly Folders.FolderSync? _folderSync;
    private readonly TrayCli _cli;
    private readonly IInstallationService _installations;
    private readonly MachineLinks? _links;
    private readonly ILogger<LocalBackend> _logger;
    private readonly bool _saved;
    private readonly ISessionSource _sessions;
    private readonly ServerSetupService? _setup;
    private readonly SshConfigSync? _sshConfig;
    private readonly AppState _state;

    internal LocalBackend(BackendParts parts, ILogger<LocalBackend> logger)
    {
        State = parts.State;
        Machines = parts.Machines;
        Sessions = parts.Sessions;
        Subscriptions = parts.Subscriptions;
        Settings = parts.Settings;
        Installations = parts.Installations;
        Launch = parts.Launch;
        Folders = parts.Folders ?? new Api.FoldersApi(null);
        _folderSync = parts.FolderSync;
        Runners = parts.Runners;
        RunnerActions = parts.RunnerActions;
        IdeHelpers = parts.IdeHelpers;
        LaunchWatch = parts.LaunchWatch;
        Remote = parts.Remote;
        Mode = parts.Mode;
        _state = parts.AppState;
        _saved = parts.Saved;
        _sessions = parts.SessionSource;
        _installations = parts.InstallationService;
        _sshConfig = parts.SshConfig;
        _setup = parts.Setup;
        _links = parts.Links;
        _agents = parts.Agents;
        _cli = parts.Cli;
        _logger = logger;
    }

    /// <summary>The folder mappings' daemon stopped, the links to the servers closed.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_folderSync is not null) await _folderSync.DisposeAsync().ConfigureAwait(false);
        if (_links is not null) await _links.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>
    ///     A client said hello: the stored servers are connected from now on, and the folder mappings synchronized (the
    ///     first time).
    /// </summary>
    public void ClientAttached()
    {
        _links?.Start();
        _folderSync?.Start();
    }

    /// <summary>
    ///     Off the caller's thread: prunes old status records and launch markers, logs the installs it finds, writes the
    ///     tray's SSH configuration (a desktop's), sets the agents' status lines up (a server's: no installer runs there).
    /// </summary>
    public void Start()
    {
        _ = Task.Run(Housekeeping);
        _ = Task.Run(LogInstalls);
        _sshConfig?.Start();
        if (Mode == BackendMode.Server) _ = Task.Run(ServerStatusLines);
    }

    /// <summary>
    ///     What a launch of the CLI's <c>run</c> reads, from the state in use; null when that is not the saved one (the
    ///     CLI reads the database itself then).
    /// </summary>
    public LaunchSettings? AnswerLaunch(LaunchQuery query)
    {
        return _saved ? LaunchSettings.From(query, _state.Config, _state.Accounts) : null;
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

    /// <summary>
    ///     A server's Claude Code and Antigravity CLI report their limits through the status line, as on a desktop: it
    ///     names this server's CLI (by its path through <c>current</c>), set where the block is free or the tray's already.
    /// </summary>
    private void ServerStatusLines()
    {
        foreach (var agent in _agents.All.Where(agent => agent.StatusLine is not null))
        {
            var file = agent.StatusLine!.FileFor(_cli);
            if (agent.Kind != Domain.Agents.AgentKind.Claude && agent.FindExecutable() is null &&
                !Directory.Exists(Path.GetDirectoryName(file.SettingsPath)))
                continue;

            try
            {
                _logger.LogInformation("status line of {Agent}: {Outcome}", agent.StatusLine.Name, file.Install());
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
            {
                _logger.LogError(error, "status line of {Agent}: {File} could not be set", agent.StatusLine.Name,
                    file.SettingsPath);
            }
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
