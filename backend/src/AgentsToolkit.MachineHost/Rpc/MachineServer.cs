using System.Collections.Concurrent;
using System.Text.Json;
using AgentsToolkit.MachineHost.Launch;
using AgentsToolkit.MachineHost.Runners;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Json;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.MachineHost.Rpc;

/// <summary>
///     A machine on its channel (<see cref="MachineProtocol" />): every backend that reaches it a connection of its own,
///     served by <see cref="MachineEndpoints" /> once it said hello, and told when the machine's published state changes. A
///     runner (the CLI's <c>run</c>, <see cref="RunnerProtocol" />) that attaches on a connection is kept in the registry
///     while its connection is open. It counts its company (backends and runners: the agents' sessions outlive the
///     backends' connections), so the process can end when none is left (<see cref="IdleSince" />), and logs every
///     refused call.
/// </summary>
public sealed class MachineServer : IAsyncDisposable
{
    /// <summary>When the last backend or runner went (or the server started without one); null while any is connected.</summary>
    public DateTime? IdleSince
    {
        get
        {
            lock (_gate)
            {
                return _backends.IsEmpty && _runners.Count == 0 ? _idleSince : null;
            }
        }
    }

    /// <summary>Whether a backend ever said hello or a runner ever attached (also one that is gone again).</summary>
    public bool HadCompany => Volatile.Read(ref _hadCompany);

    private readonly RunnerActions _actions;
    private readonly ConcurrentDictionary<RpcConnection, bool> _backends = new();
    private readonly Lock _gate = new();
    private readonly ILocalListener _listener;
    private readonly ILogger<MachineServer> _logger;
    private readonly OpenedSessions? _opened;
    private readonly IMachineHost _machine;
    private readonly RpcEndpoints _methods;
    private readonly RunnerRegistry _runners;
    private readonly CancellationTokenSource _stop = new();
    private bool _hadCompany;
    private DateTime _idleSince = DateTime.UtcNow;

    /// <param name="runners">The runners attached on this channel.</param>
    /// <param name="actions">What a runner's last request does.</param>
    /// <param name="opened">The sessions agents opened here, whose prompts wait for their runners; null: none are.</param>
    public MachineServer(IMachineHost machine, RunnerRegistry runners, RunnerActions actions, ILocalListener listener,
        ILogger<MachineServer> logger, OpenedSessions? opened = null)
    {
        _opened = opened;
        _machine = machine;
        _runners = runners;
        _actions = actions;
        _listener = listener;
        _logger = logger;
        _methods = MachineEndpoints.Of(machine);
        machine.State.Changed += (_, _) => Broadcast(MachineProtocol.StateChanged, machine.State.Current);
        machine.Launches.PromptNotTyped += (_, untyped) => Broadcast(MachineProtocol.PromptNotTyped, untyped);
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);
        _listener.Dispose();
        foreach (var connection in _backends.Keys.Concat(_runners.Connections))
            await connection.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>Accepts connections until disposed.</summary>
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
                _logger.LogError(error, "machine: could not accept a connection");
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
            Error = (method, error) => _logger.LogError(error, "machine: {Method} failed", method),
            Refused = (method, refusal) => _logger.LogWarning("machine: {Method} refused ({Kind}): {Message}", method,
                refusal.Code, refusal.Message)
        });
        _ = connection.Completion.ContinueWith(_ => Forget(connection), TaskScheduler.Default);
        connection.Start();
    }

    private Task<JsonElement?> Handle(RpcConnection connection, string method, RpcParams parameters,
        CancellationToken cancel)
    {
        switch (method)
        {
            case MachineProtocol.Hello:
                return Task.FromResult<JsonElement?>(Welcome(connection, parameters.As<MachineHello>()));
            case RunnerProtocol.Attach:
                return Task.FromResult<JsonElement?>(AttachRunner(connection, parameters.As<RunnerAttach>()));
            case RunnerProtocol.End:
                _actions.Ended(connection, parameters.Get<int>("exitCode"), parameters.Get<bool>("stopped"));
                return Task.FromResult<JsonElement?>(null);
            default:
                if (!_backends.ContainsKey(connection))
                    throw new BackendException(BackendErrorCode.InvalidArgument,
                        $"{method} before {MachineProtocol.Hello}: the machine protocol starts with a hello.");

                return _methods.HandleAsync(method, parameters, cancel);
        }
    }

    /// <summary>
    ///     The connection becomes a backend's: it hears the state's changes from now on. A backend of another protocol is
    ///     welcomed all the same, so that it reads this machine's version and build and decides (an update, most likely).
    /// </summary>
    private JsonElement Welcome(RpcConnection connection, MachineHello hello)
    {
        lock (_gate)
        {
            _backends[connection] = true;
            _hadCompany = true;
        }

        _logger.LogInformation("machine: a backend connected (machine protocol {Protocol}, build {Build})",
            hello.Protocol, hello.Build);
        return JsonSerializer.SerializeToElement(
            new MachineWelcome(MachineProtocol.Version, BackendBuild.Current, _machine.State.Current),
            ProtocolJson.Info<MachineWelcome>());
    }

    /// <summary>The connection becomes a runner's, until it closes.</summary>
    private JsonElement AttachRunner(RpcConnection connection, RunnerAttach runner)
    {
        if (runner.Protocol != RunnerProtocol.Version)
        {
            _logger.LogWarning("machine: runner pid {Pid} speaks runner protocol {Theirs}, this machine {Ours}",
                runner.Pid, runner.Protocol, RunnerProtocol.Version);
            throw new BackendException(BackendErrorCode.InvalidArgument,
                $"The machine speaks runner protocol {RunnerProtocol.Version}, not {runner.Protocol}.");
        }

        lock (_gate)
        {
            _runners.Attach(connection, runner);
            _hadCompany = true;
        }

        _opened?.RunnerAttached(new AttachedRunner(runner, connection));

        _logger.LogInformation(
            "machine: runner pid {Pid} attached ({Agent} pid {AgentPid} in {Folder}, can {Can}, build {Build}{Session})",
            runner.Pid, runner.Agent, runner.AgentPid, runner.Folder,
            runner.Can.Count == 0 ? "nothing more" : string.Join(",", runner.Can), runner.Build ?? "?",
            runner.ServerLaunch is { } session ? $", tmux session {session}" : "");
        return JsonSerializer.SerializeToElement(new RunnerWelcome(RunnerProtocol.Version, Environment.ProcessId),
            ProtocolJson.Info<RunnerWelcome>());
    }

    private void Forget(RpcConnection connection)
    {
        lock (_gate)
        {
            if (_backends.TryRemove(connection, out bool _))
                _logger.LogInformation("machine: a backend disconnected");
            else if (_runners.Detach(connection) is { } runner)
                _logger.LogInformation("machine: runner pid {Pid} detached ({Agent} pid {AgentPid})", runner.Pid,
                    runner.Agent, runner.AgentPid);

            if (_backends.IsEmpty && _runners.Count == 0) _idleSince = DateTime.UtcNow;
        }
    }

    private void Broadcast<T>(string method, T parameters)
    {
        foreach (var connection in _backends.Keys) connection.Notify(method, parameters);
    }
}
