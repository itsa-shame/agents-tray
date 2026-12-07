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
/// </summary>
public sealed class BackendServer : IAsyncDisposable
{
    /// <summary>When the last client went (or the server started without one); null while any is connected.</summary>
    public DateTime? IdleSince
    {
        get
        {
            lock (_gate)
            {
                return _connections.IsEmpty ? _idleSince : null;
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

    public BackendServer(LocalBackend backend, ILocalListener listener, ILogger<BackendServer> logger)
    {
        _backend = backend;
        _listener = listener;
        _logger = logger;
        _methods = new BackendMethods(backend);
        backend.State.Changed += (_, _) => Broadcast(BackendProtocol.StateChanged, Published());
        backend.Launch.ScriptFailed += (_, failure) => Broadcast(BackendProtocol.ScriptFailed, failure);
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);
        _listener.Dispose();
        foreach (var connection in _connections.Keys) await connection.DisposeAsync().ConfigureAwait(false);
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
            Error = (method, error) => _logger.LogError(error, "backend: {Method} failed", method)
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
                _logger.LogInformation("backend: {Client} connected (protocol {Protocol}, build {Build})", hello.Client,
                    hello.Protocol, hello.Build ?? "?");
                var welcome = new BackendWelcome(BackendProtocol.Version, _backend.State.Info, Published(),
                    BackendBuild.Current);
                return Task.FromResult<JsonElement?>(JsonSerializer.SerializeToElement(welcome, ProtocolJson.Info<BackendWelcome>()));
            case BackendProtocol.Exit:
                _logger.LogInformation("backend: {Client} asked it to exit", _connections.GetValueOrDefault(connection));
                _exit.TrySetResult();
                return Task.FromResult<JsonElement?>(null);
            default:
                return _methods.HandleAsync(method, parameters, cancel);
        }
    }

    private void Forget(RpcConnection connection)
    {
        lock (_gate)
        {
            if (_connections.TryRemove(connection, out var client))
                _logger.LogInformation("backend: {Client} disconnected", client);
            if (_connections.IsEmpty) _idleSince = DateTime.UtcNow;
        }
    }

    private PublishedState Published()
    {
        return PublishedState.Of(_backend.State.Config, _backend.State.Accounts);
    }

    private void Broadcast<T>(string method, T parameters)
    {
        foreach (var connection in _connections.Keys) connection.Notify(method, parameters);
    }
}
