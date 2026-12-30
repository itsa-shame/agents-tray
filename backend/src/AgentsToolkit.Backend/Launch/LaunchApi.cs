using System.Collections.Concurrent;
using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.MachineHost.Launch;
using AgentsToolkit.MachineHost.Local;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch;
using AgentsToolkit.Core.Services.Launch.Helpers;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;

namespace AgentsToolkit.Backend.Launch;

/// <summary>
///     The launch API over the launch service: a terminal opens on the caller's thread, as before; osascript's late
///     failures come with what macOS answers about the permission. On a server a sign-in and a CLI's install, switch or uninstall run in a terminal here through <c>ssh -t</c> (<see cref="ServerTerminals" />);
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
    private readonly MachineHosts _hosts;
    private readonly SessionOpener _open;
    private readonly Func<string, AgentSessions> _allowed;

    /// <summary>The servers' headless runs by id, so a later call finds the machine; the others are this computer's.</summary>
    private readonly ConcurrentDictionary<string, string> _serverRuns = new(StringComparer.Ordinal);

    /// <param name="open">How a launch opens a terminal here (<see cref="SessionOpener" />): every launch, an agent's too.</param>
    /// <param name="passes">The launches' passes, taken back when a launch is cancelled; null: none are written.</param>
    /// <param name="allowed">What an agent's token allows (<see cref="AgentPermissions.OfToken" />).</param>
    internal LaunchApi(ILaunchService launches, string dataDir, LaunchWatch watch, MachineRouter router,
        ServerTerminals servers, ServerLaunches? serverLaunches, IdeLaunchPasses? passes, MachineHosts hosts,
        SessionOpener open, Func<string, AgentSessions> allowed, MachineLinks? links)
    {
        _allowed = allowed;
        _hosts = hosts;
        _open = open;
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
        _hosts.Local.Launches.PromptNotTyped += (_, untyped) => PromptNotTyped?.Invoke(this, untyped);
        if (links is not null) links.PromptNotTyped += (_, untyped) => PromptNotTyped?.Invoke(this, untyped);
    }

    public event EventHandler<ScriptFailure>? ScriptFailed;

    public event EventHandler<HelperSilence>? HelperSilent;

    public event EventHandler<LaunchSettled>? LaunchSettled;

    public event EventHandler<UntypedPrompt>? PromptNotTyped;

    /// <summary>A started launch comes with its id, and the watch tells when its agent opened.</summary>
    public Task<LaunchOutcome> LaunchAsync(LaunchRequest request)
    {
        return MachineRouter.IsLocal(request.MachineId) ? _open(request) : OnServerAsync(request);
    }

    /// <summary>A terminal here for a request of this computer, watched until its agent opened.</summary>
    internal static async Task<LaunchOutcome> OpenHereAsync(ILaunchService launches, LaunchWatch watch,
        LaunchRequest request)
    {
        var outcome = await BackendErrors.Now(() => launches.Launch(request)).ConfigureAwait(false);
        return outcome is LaunchOutcome.Started started
            ? started with { LaunchId = watch.Watch(request, started.LaunchId) }
            : outcome;
    }

    public async Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt, string token, bool send)
    {
        AgentPermissions.RequireOpen(_allowed(token), send);
        if (!MachineRouter.IsLocal(request.MachineId))
            return await Servers().OpenSessionAsync(request, prompt, send).ConfigureAwait(false);

        var here = _hosts.Local.Launches;
        var opened = await here.OpenSessionAsync(request, prompt, send).ConfigureAwait(false);
        return opened.Ticket is { } ticket
            ? opened with { Prompt = await here.PromptAsync(ticket).ConfigureAwait(false), Ticket = null }
            : opened;
    }

    public async Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt, string token, int caller)
    {
        AgentPermissions.RequireHeadless(_allowed(token));
        if (MachineRouter.IsLocal(request.MachineId))
            return await _hosts.Local.Launches.RunHeadlessAsync(request, prompt, caller).ConfigureAwait(false);

        var run = await Servers().RunHeadlessAsync(request, prompt).ConfigureAwait(false);
        _serverRuns[run.Id] = request.MachineId!;
        return run;
    }

    public Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds)
    {
        return _hosts.Launches(_serverRuns.GetValueOrDefault(id)).HeadlessRunAsync(id, waitSeconds);
    }

    public Task<HeadlessRun> StopHeadlessAsync(string id)
    {
        return _hosts.Launches(_serverRuns.GetValueOrDefault(id)).StopHeadlessAsync(id);
    }

    private ServerLaunches Servers()
    {
        return _serverLaunches ??
               throw new BackendException(BackendErrorCode.Unsupported, "This backend starts no agents on servers.");
    }

    public Task<LaunchOutcome> InstallAsync(string? machineId, AgentKind agent, InstallMethod method)
    {
        return MachineRouter.IsLocal(machineId)
            ? BackendErrors.Now(() => _launches.Install(agent, method))
            : _servers.OpenAsync(machineId!, "install", agent, server => server.InstallAsync(agent, method), null);
    }

    public Task<LaunchOutcome> SwitchAsync(AgentInstall install, string version)
    {
        return MachineRouter.IsLocal(install.MachineId)
            ? BackendErrors.Now(() => _launches.Switch(install, version))
            : _servers.OpenAsync(install.MachineId!, "switch", install.Agent,
                server => server.SwitchAsync(install, version), null);
    }

    public Task<LaunchOutcome> UninstallAsync(AgentInstall install)
    {
        return MachineRouter.IsLocal(install.MachineId)
            ? BackendErrors.Now(() => _launches.Uninstall(install))
            : _servers.OpenAsync(install.MachineId!, "uninstall", install.Agent,
                server => server.UninstallAsync(install), null);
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
                server => server.SignInAsync(request.Agent, request.AccountId),
                SubscriptionKeys.Of(request.MachineId, request.AccountId)).ConfigureAwait(false);

        var servers = Servers();
        if (request.CallId is not { } callId) return await servers.LaunchAsync(request).ConfigureAwait(false);

        using var cancel = new CancellationTokenSource();
        if (!_calls.TryAdd(callId, cancel))
            throw new BackendException(BackendErrorCode.InvalidArgument, $"A launch with the call id {callId} waits already.");
        try
        {
            return await servers.LaunchAsync(request, cancel.Token).ConfigureAwait(false);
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
