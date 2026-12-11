using AgentsTray.Backend.Ide;
using AgentsTray.Backend.Launch;
using AgentsTray.Backend.Machines;
using AgentsTray.Backend.Runners;
using AgentsTray.Backend.Sessions;
using AgentsTray.Core.Services.Installations;
using AgentsTray.Core.Services.Remote;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend;

/// <summary>
///     The backend in one object: the state it publishes and its APIs (made by <see cref="BackendFactory" />), the work
///     it does once at its start, and the answer to the CLI's question about a launch.
/// </summary>
public sealed class LocalBackend : IBackend
{
    public IBackendState State { get; }

    public IMachinesApi Machines { get; }

    public ISessionsApi Sessions { get; }

    public ISubscriptionsApi Subscriptions { get; }

    public ISettingsApi Settings { get; }

    public IInstallationsApi Installations { get; }

    public ILaunchApi Launch { get; }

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

    private readonly IInstallationService _installations;
    private readonly ILogger<LocalBackend> _logger;
    private readonly bool _saved;
    private readonly ISessionSource _sessions;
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
        _logger = logger;
    }

    /// <summary>
    ///     Off the caller's thread: prunes old status records and launch markers, logs the installs it finds, writes the
    ///     tray's SSH configuration (a desktop's).
    /// </summary>
    public void Start()
    {
        _ = Task.Run(Housekeeping);
        _ = Task.Run(LogInstalls);
        _sshConfig?.Start();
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
