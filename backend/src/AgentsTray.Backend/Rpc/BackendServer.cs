using System.Collections.Concurrent;
using System.Text.Json;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Json;
using AgentsTray.Protocol.Models;
using AgentsTray.Protocol.Rpc;
using AgentsTray.Transport;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend.Rpc;

/// <summary>
///     The backend on its channel: every client a connection of its own, served by <see cref="BackendMethods" />; a
///     change of the state and osascript's late failures go to every client. It counts its clients, so the process can
///     end when none is left (<see cref="IdleSince" />), and ends at once when one asks (<see cref="ExitRequested" />).
///     A runner (the CLI's <c>run</c>, <see cref="RunnerProtocol" />) that attaches on a connection is no client: it is kept
///     in <see cref="LocalBackend.Runners" /> while its connection is open and hears no notification; it keeps a desktop's
///     backend from ending only in server mode (<see cref="BackendMode.Server" />, where the agents' sessions outlive the
///     connections), which also logs every refused call.
/// </summary>
public sealed class BackendServer : IAsyncDisposable
{
    /// <summary>
    ///     When the last client went (or the server started without one); null while any is connected. In server mode a
    ///     runner counts as company too: null while a client or a runner is attached.
    /// </summary>
    public DateTime? IdleSince
    {
        get
        {
            lock (_gate)
            {
                if (_backend.Mode != BackendMode.Server) return DesktopIdleSince();

                return _connections.IsEmpty && _backend.Runners.Count == 0 ? _companyIdleSince : null;
            }
        }
    }

    /// <summary>Ends when a client asked the backend to exit.</summary>
    public Task ExitRequested => _exit.Task;

    private readonly LocalBackend _backend;
    private readonly ConcurrentDictionary<RpcConnection, string> _connections = new();
    private readonly TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Lock _gate = new();
    private readonly ILocalListener _listener;
    private readonly ILogger<BackendServer> _logger;
    private readonly BackendMethods _methods;
    private readonly CancellationTokenSource _stop = new();
    private DateTime _idleSince = DateTime.UtcNow;
    private DateTime _companyIdleSince = DateTime.UtcNow;

    public BackendServer(LocalBackend backend, ILocalListener listener, ILogger<BackendServer> logger)
    {
        _backend = backend;
        _listener = listener;
        _logger = logger;
        _methods = new BackendMethods(backend);
        backend.State.Changed += (_, _) => Broadcast(BackendProtocol.StateChanged, Published());
        backend.Launch.ScriptFailed += (_, failure) => Broadcast(BackendProtocol.ScriptFailed, failure);
        backend.Launch.HelperSilent += (_, silence) => Broadcast(BackendProtocol.HelperSilent, silence);
        backend.Launch.LaunchSettled += (_, settled) => Broadcast(BackendProtocol.LaunchSettled, settled);
        backend.Machines.Progress += (_, progress) => Broadcast(BackendProtocol.MachinesProgress, progress);
        backend.Machines.Changed += (_, change) => Broadcast(BackendProtocol.MachinesChanged, change);
        backend.Folders.Changed += (_, change) => Broadcast(BackendProtocol.FoldersChanged, change);
    }

    /// <summary>
    ///     A desktop's: no client, and no setup, update or clean going on (docs/remote-agents/PLAN.md, R3: a client that
    ///     quits mid-run must not end the run); then since the later of the two ended. Call under the gate.
    /// </summary>
    private DateTime? DesktopIdleSince()
    {
        return DesktopIdle(!_connections.IsEmpty, _idleSince, _backend.WorkIdleSince);
    }

    /// <param name=connected>Whether a client is connected.</param>
    /// <param name=clientsGone>When the last client went.</param>
    /// <param name=workIdle>When the last setup, update or clean ended; null while one goes on.</param>
    internal static DateTime? DesktopIdle(bool connected, DateTime clientsGone, DateTime? workIdle)
    {
        if (connected || workIdle is not { } work) return null;

        return work > clientsGone ? work : clientsGone;
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);
        _listener.Dispose();
        foreach (var connection in _connections.Keys.Concat(_backend.Runners.Connections))
            await connection.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>Accepts clients until disposed.</summary>
    public async Task RunAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            Stream stream;
            try
            {
                stream = await _listener.AcceptAsync(_stop.Token).ConfigureAwait(false);
            }
            catch (Exception error) when (error is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }
            catch (IOException error)
            {
                _logger.LogError(error, "backend: could not accept a client");
                continue;
            }

            Serve(stream);
        }
    }

    private void Serve(Stream stream)
    {
        RpcConnection? connection = null;
        connection = new RpcConnection(stream, new RpcHandlers
        {
            Request = (method, parameters, cancel) => Handle(connection!, method, parameters, cancel),
            Notification = (method, parameters) => Notified(connection!, method, parameters),
            Error = (method, error) => _logger.LogError(error, "backend: {Method} failed", method),
            Refused = _backend.Mode == BackendMode.Server ? LogRefusal : null
        });
        lock (_gate)
        {
            _connections[connection] = "?";
        }

        _ = connection.Completion.ContinueWith(_ => Forget(connection), TaskScheduler.Default);
        connection.Start();
    }

    private Task<JsonElement?> Handle(RpcConnection connection, string method, RpcParams parameters,
        CancellationToken cancel)
    {
        switch (method)
        {
            case BackendProtocol.Hello:
                var hello = new BackendHello(parameters.Get<int>("protocol"), parameters.Get<string>("client"),
                    parameters.Optional<string>("build"));
                _connections[connection] = hello.Client;
                _backend.ClientAttached();
                _logger.LogInformation("backend: {Client} connected (protocol {Protocol}, build {Build})", hello.Client,
                    hello.Protocol, hello.Build ?? "?");
                var welcome = new BackendWelcome(BackendProtocol.Version, _backend.State.Info, Published(),
                    BackendBuild.Current);
                return Task.FromResult<JsonElement?>(JsonSerializer.SerializeToElement(welcome, ProtocolJson.Info<BackendWelcome>()));
            case RunnerProtocol.Attach:
                return Task.FromResult<JsonElement?>(AttachRunner(connection, parameters.As<RunnerAttach>()));
            case IdeProtocol.Attach:
                return Task.FromResult<JsonElement?>(AttachIdeHelper(connection, parameters.As<IdeAttach>()));
            case RunnerProtocol.End:
                _backend.RunnerActions.Ended(connection, parameters.Get<int>("exitCode"), parameters.Get<bool>("stopped"));
                return Task.FromResult<JsonElement?>(null);
            case BackendProtocol.Exit:
                _logger.LogInformation("backend: {Client} asked it to exit", _connections.GetValueOrDefault(connection));
                _exit.TrySetResult();
                return Task.FromResult<JsonElement?>(null);
            default:
                return _methods.HandleAsync(method, parameters, cancel);
        }
    }

    /// <summary>An IDE helper's notifications (docs/protocol/ide-helpers.md); others are ignored.</summary>
    private void Notified(RpcConnection connection, string method, RpcParams parameters)
    {
        switch (method)
        {
            case IdeProtocol.Folders:
                _backend.IdeHelpers.Folders(connection, parameters.As<IdeFolders>());
                break;
            case IdeProtocol.TabClosed:
                _backend.IdeHelpers.TabClosed(connection, parameters.Get<string>("launch"));
                break;
        }
    }

    /// <summary>The connection becomes an IDE helper's: out of the clients (it keeps no idle backend alive), into the hub.</summary>
    private JsonElement AttachIdeHelper(RpcConnection connection, IdeAttach attach)
    {
        var welcome = _backend.IdeHelpers.Attach(connection, attach);
        lock (_gate)
        {
            if (_connections.TryRemove(connection, out _) && _connections.IsEmpty)
            {
                _idleSince = DateTime.UtcNow;
                if (_backend.Runners.Count == 0) _companyIdleSince = _idleSince;
            }
        }

        return JsonSerializer.SerializeToElement(welcome, ProtocolJson.Info<IdeWelcome>());
    }

    /// <summary>The connection becomes a runner's: out of the clients, into the runners, until it closes.</summary>
    private JsonElement AttachRunner(RpcConnection connection, RunnerAttach runner)
    {
        if (runner.Protocol != RunnerProtocol.Version)
        {
            _logger.LogWarning("backend: runner pid {Pid} speaks runner protocol {Theirs}, this backend {Ours}",
                runner.Pid, runner.Protocol, RunnerProtocol.Version);
            throw new BackendException(BackendErrorCode.InvalidArgument,
                $"The backend speaks runner protocol {RunnerProtocol.Version}, not {runner.Protocol}.");
        }

        lock (_gate)
        {
            if (_connections.TryRemove(connection, out _) && _connections.IsEmpty) _idleSince = DateTime.UtcNow;
            _backend.Runners.Attach(connection, runner);
        }

        _backend.LaunchWatch.RunnerAttached(runner);

        _logger.LogInformation(
            "backend: runner pid {Pid} attached ({Agent} pid {AgentPid} in {Folder}, can {Can}, build {Build}{Session})",
            runner.Pid, runner.Agent, runner.AgentPid, runner.Folder,
            runner.Can.Count == 0 ? "nothing more" : string.Join(",", runner.Can), runner.Build ?? "?",
            runner.Machine is { } machine ? $", server {machine}'s session {runner.Launch}"
            : runner.ServerLaunch is { } session ? $", tmux session {session}" : "");
        return JsonSerializer.SerializeToElement(new RunnerWelcome(RunnerProtocol.Version, Environment.ProcessId),
            ProtocolJson.Info<RunnerWelcome>());
    }

    private void Forget(RpcConnection connection)
    {
        lock (_gate)
        {
            if (_connections.TryRemove(connection, out var client))
            {
                _logger.LogInformation("backend: {Client} disconnected", client);
                if (_connections.IsEmpty) _idleSince = DateTime.UtcNow;
            }
            else if (_backend.IdeHelpers.Detach(connection))
            {
                // The hub logged it.
            }
            else if (_backend.Runners.Detach(connection) is { } runner)
            {
                _logger.LogInformation("backend: runner pid {Pid} detached ({Agent} pid {AgentPid})", runner.Pid,
                    runner.Agent, runner.AgentPid);
            }

            if (_connections.IsEmpty && _backend.Runners.Count == 0) _companyIdleSince = DateTime.UtcNow;
        }
    }

    /// <summary>Server mode: a call answered with a refusal leaves a line in the log (its message holds no secret).</summary>
    private void LogRefusal(string method, BackendException refusal)
    {
        _logger.LogWarning("backend: {Method} refused ({Kind}): {Message}", method, refusal.Code, refusal.Message);
    }

    private PublishedState Published()
    {
        var state = _backend.State;
        return PublishedState.Of(state.Config, state.Accounts, state.Servers);
    }

    private void Broadcast<T>(string method, T parameters)
    {
        foreach (var connection in _connections.Keys) connection.Notify(method, parameters);
    }
}
