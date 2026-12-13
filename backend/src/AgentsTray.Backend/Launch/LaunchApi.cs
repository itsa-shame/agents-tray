using System.Collections.Concurrent;
using AgentsTray.MachineHost.Errors;
using AgentsTray.Backend.Machines;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Launch;

/// <summary>
///     The launch API over the launch service: a terminal opens on the caller's thread, as before; osascript's late
///     failures come with what macOS answers about the permission. On a server a sign-in, <c>claude setup-token</c> and a
///     CLI's install, switch or uninstall run in a terminal here through <c>ssh -t</c> (<see cref="ServerTerminals" />);
///     an agent there starts in the launch method here, attached to its tmux session there (<see cref="ServerLaunches" />).
///     A server's launch with a <c>callId</c> can be cancelled while it waits for its folder's first copy; a started launch
///     until its agent opened.
/// </summary>
public sealed class LaunchApi : ILaunchApi
{
    /// <summary>The server launches that wait, by their request's call id.</summary>
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _calls = new(StringComparer.Ordinal);

    private readonly string _dataDir;
    private readonly ILaunchService _launches;
    private readonly IdeLaunchPasses? _passes;
    private readonly MachineRouter _router;
    private readonly ServerTerminals _servers;
    private readonly ServerLaunches? _serverLaunches;
    private readonly LaunchWatch _watch;

    /// <param name="passes">The launches' passes, taken back when a launch is cancelled; null: none are written.</param>
    internal LaunchApi(ILaunchService launches, string dataDir, LaunchWatch watch, MachineRouter router,
        ServerTerminals servers, ServerLaunches? serverLaunches, IdeLaunchPasses? passes)
    {
        _serverLaunches = serverLaunches;
        _passes = passes;
        _launches = launches;
        _dataDir = dataDir;
        _watch = watch;
        _router = router;
        _servers = servers;
        _launches.ScriptFailed += OnScriptFailed;
        _launches.HelperSilent += OnHelperSilent;
        _watch.Settled += settled => LaunchSettled?.Invoke(this, settled);
    }

    public event EventHandler<ScriptFailure>? ScriptFailed;

    public event EventHandler<HelperSilence>? HelperSilent;

    public event EventHandler<LaunchSettled>? LaunchSettled;

    /// <summary>A started launch comes with its id, and the watch tells when its agent opened.</summary>
    public async Task<LaunchOutcome> LaunchAsync(LaunchRequest request)
    {
        if (!MachineRouter.IsLocal(request.MachineId)) return await OnServerAsync(request).ConfigureAwait(false);

        var outcome = await BackendErrors.Now(() => _launches.Launch(request)).ConfigureAwait(false);
        return outcome is LaunchOutcome.Started started
            ? started with { LaunchId = _watch.Watch(request, started.LaunchId) }
            : outcome;
    }

    /// <summary>setup-token's window stays: the token is read from it.</summary>
    public Task<LaunchOutcome> SetupTokenAsync(string? machineId)
    {
        return MachineRouter.IsLocal(machineId)
            ? BackendErrors.Now(() => _launches.SetupToken())
            : _servers.OpenAsync(machineId!, "setup-token", AgentKind.Claude, server => server.SetupTokenAsync(),
                true, null);
    }

    public Task<LaunchOutcome> InstallAsync(string? machineId, AgentKind agent, InstallMethod method)
    {
        return MachineRouter.IsLocal(machineId)
            ? BackendErrors.Now(() => _launches.Install(agent, method))
            : _servers.OpenAsync(machineId!, "install", agent, server => server.InstallAsync(agent, method), false,
                null);
    }

    public Task<LaunchOutcome> SwitchAsync(AgentInstall install, string version)
    {
        return MachineRouter.IsLocal(install.MachineId)
            ? BackendErrors.Now(() => _launches.Switch(install, version))
            : _servers.OpenAsync(install.MachineId!, "switch", install.Agent,
                server => server.SwitchAsync(install, version), false, null);
    }

    public Task<LaunchOutcome> UninstallAsync(AgentInstall install)
    {
        return MachineRouter.IsLocal(install.MachineId)
            ? BackendErrors.Now(() => _launches.Uninstall(install))
            : _servers.OpenAsync(install.MachineId!, "uninstall", install.Agent,
                server => server.UninstallAsync(install), false, null);
    }

    public Task<LaunchOutcome> OpenFolderAsync(string folder)
    {
        return BackendErrors.Now(() => _launches.OpenFolder(folder));
    }

    public Task<LaunchOutcome> OpenDataFolderAsync()
    {
        try
        {
            Directory.CreateDirectory(_dataDir);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult<LaunchOutcome>(new LaunchOutcome.Failed(error.Message));
        }

        return OpenFolderAsync(_dataDir);
    }

    public Task<string> AutomaticTerminalAsync()
    {
        return BackendErrors.Now(() => _launches.AutomaticTerminal());
    }

    /// <summary>A scan reads folders: on the thread pool.</summary>
    public Task<LaunchAppsSnapshot> AppsAsync(bool fresh)
    {
        return BackendErrors.OffThread(() => _launches.Apps(fresh));
    }

    /// <summary>An extension's install runs the IDE's command line for seconds: on the thread pool.</summary>
    public Task<HelperInstallOutcome> InstallHelperAsync(string appId)
    {
        return BackendErrors.OffThread(() => _launches.InstallHelper(appId));
    }

    /// <summary>
    ///     A server's sign-in runs in a terminal here through ssh, in the subscription's launch method; an agent there
    ///     starts in that method too, attached to its tmux session there.
    /// </summary>
    private async Task<LaunchOutcome> OnServerAsync(LaunchRequest request)
    {
        if (_router.Unknown(request.MachineId) is { } unknown) throw unknown;

        if (request.SignIn)
            return await _servers.OpenAsync(request.MachineId!, "sign-in", request.Agent,
                server => server.SignInAsync(request.Agent, request.AccountId), false,
                SubscriptionKeys.Of(request.MachineId, request.AccountId)).ConfigureAwait(false);

        if (_serverLaunches is null)
            throw new BackendException(BackendErrorCode.Unsupported, "This backend starts no agents on servers.");

        if (request.CallId is not { } callId) return await _serverLaunches.LaunchAsync(request).ConfigureAwait(false);

        using var cancel = new CancellationTokenSource();
        if (!_calls.TryAdd(callId, cancel))
            throw new BackendException(BackendErrorCode.InvalidArgument, $"A launch with the call id {callId} waits already.");
        try
        {
            return await _serverLaunches.LaunchAsync(request, cancel.Token).ConfigureAwait(false);
        }
        finally
        {
            _calls.TryRemove(KeyValuePair.Create(callId, cancel));
        }
    }

    public Task<bool> CancelAsync(string id)
    {
        if (_calls.TryGetValue(id, out var call))
        {
            try
            {
                call.Cancel();
                return Task.FromResult(true);
            }
            catch (ObjectDisposedException)
            {
                // The call answered meanwhile: what it started is a launch now, cancelled below by its id if watched.
            }
        }

        if (!_watch.Cancel(id)) return Task.FromResult(false);

        _passes?.DropPass(id);
        return Task.FromResult(true);
    }

    private void OnHelperSilent(HelperSilence silence)
    {
        _watch.Dropped(silence.Launch);
        HelperSilent?.Invoke(this, silence);
    }

    private void OnScriptFailed(CommandResult result)
    {
        ScriptFailed?.Invoke(this,
            new ScriptFailure(AutomationConsent.FromLaunchFailure(result), result.Error.Trim()));
    }
}
