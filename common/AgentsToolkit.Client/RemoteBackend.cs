using AgentsToolkit.Client.Api;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Client;

/// <summary>
///     The backend in another process, as <see cref="IBackend" />. A call to a backend that has gone connects again
///     first through its connector (starting it, when the options name an executable), and the state it then publishes
///     replaces the mirror; a connection made without reconnecting (a server's backend, whose link the local backend
///     watches and makes again itself) fails such a call as <see cref="BackendErrorCode.Unavailable" /> instead.
/// </summary>
public sealed class RemoteBackend : IBackend, IAsyncDisposable
{
    public IBackendState State => _state;

    public IMachinesApi Machines => _machines;

    public ISessionsApi Sessions { get; }

    public ISubscriptionsApi Subscriptions { get; }

    public ISettingsApi Settings { get; }

    public IInstallationsApi Installations { get; }

    public ILaunchApi Launch => _launch;

    public IFoldersApi Folders => _folders;

    public IBrowsersApi Browsers { get; }

    public IMemoryApi Memory => _memory;

    public IToolkitApi Toolkit => _toolkit;

    /// <summary>Ends when the current connection ends (the backend went, the channel closed, or this was disposed).</summary>
    public Task Completion => _connection.Completion;

    private readonly SemaphoreSlim _connecting = new(1, 1);
    private readonly IBackendConnector _connector;
    private readonly RemoteFoldersApi _folders;
    private readonly RemoteLaunchApi _launch;
    private readonly RemoteMachinesApi _machines;
    private readonly RemoteMemoryApi _memory;
    private readonly RemoteToolkitApi _toolkit;
    private readonly ILogger _logger;
    private readonly bool _reconnect;
    private readonly RemoteState _state;
    private RpcConnection _connection;
    private bool _disposed;

    private RemoteBackend(IBackendConnector connector, RpcConnection connection, BackendWelcome welcome, ILogger logger,
        bool reconnect)
    {
        _connector = connector;
        _connection = connection;
        _logger = logger;
        _reconnect = reconnect;
        _state = new RemoteState(welcome);
        _machines = new RemoteMachinesApi(this);
        Sessions = new RemoteSessionsApi(this);
        Subscriptions = new RemoteSubscriptionsApi(this);
        Settings = new RemoteSettingsApi(this);
        Installations = new RemoteInstallationsApi(this);
        _launch = new RemoteLaunchApi(this);
        _folders = new RemoteFoldersApi(this);
        Browsers = new RemoteBrowsersApi(this);
        _memory = new RemoteMemoryApi(this);
        _toolkit = new RemoteToolkitApi(this);
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        await _connection.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>Connects (starting the backend when the options say how) and mirrors its state.</summary>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.Unavailable" />: no backend could be reached.</exception>
    public static Task<RemoteBackend> ConnectAsync(BackendClientOptions options, ILogger logger,
        CancellationToken cancel = default)
    {
        return ConnectAsync(new BackendConnector(options, logger), logger, cancel);
    }

    /// <summary>
    ///     Connects through <paramref name="connector" /> (now, and again whenever the connection is lost unless
    ///     <paramref name="reconnect" /> is false) and mirrors the state.
    /// </summary>
    /// <exception cref="BackendException">The connector's failure: no backend could be reached, or not one to talk to.</exception>
    public static async Task<RemoteBackend> ConnectAsync(IBackendConnector connector, ILogger logger,
        CancellationToken cancel = default, bool reconnect = true)
    {
        RemoteBackend? backend = null;
        var handlers = new RpcHandlers { Notification = (method, parameters) => backend?.OnNotification(method, parameters) };
        var (connection, welcome) = await connector.ConnectAsync(handlers, cancel).ConfigureAwait(false);
        backend = new RemoteBackend(connector, connection, welcome, logger, reconnect);
        return backend;
    }

    /// <summary>Asks the backend to exit (the tray quits) and lets the connection go; a backend that does not answer within <paramref name="wait" /> ends by itself.</summary>
    public async Task ShutdownAsync(TimeSpan wait)
    {
        try
        {
            if (!_connection.Completion.IsCompleted)
                await _connection.CallAsync(BackendProtocol.Exit, null).WaitAsync(wait).ConfigureAwait(false);
        }
        catch (Exception error) when (error is BackendException or TimeoutException)
        {
            _logger.LogInformation("backend: it did not confirm the exit ({Message})", error.Message);
        }

        await DisposeAsync().ConfigureAwait(false);
    }

    internal async Task<T> CallAsync<T>(string method, object? parameters, CancellationToken cancel = default)
    {
        var connection = await ConnectionAsync(cancel).ConfigureAwait(false);
        return await connection.CallAsync<T>(method, parameters, cancel).ConfigureAwait(false);
    }

    internal async Task<T?> CallOptionalAsync<T>(string method, object? parameters, CancellationToken cancel = default)
        where T : class
    {
        var connection = await ConnectionAsync(cancel).ConfigureAwait(false);
        return await connection.CallOptionalAsync<T>(method, parameters, cancel).ConfigureAwait(false);
    }

    internal async Task CallAsync(string method, object? parameters, CancellationToken cancel = default)
    {
        var connection = await ConnectionAsync(cancel).ConfigureAwait(false);
        await connection.CallAsync(method, parameters, cancel).ConfigureAwait(false);
    }

    /// <summary>The connection, made again when the backend has gone.</summary>
    private async Task<RpcConnection> ConnectionAsync(CancellationToken cancel)
    {
        if (!_connection.Completion.IsCompleted) return _connection;

        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_reconnect)
            throw new BackendException(BackendErrorCode.Unavailable, "The connection to the backend was lost.");

        await _connecting.WaitAsync(cancel).ConfigureAwait(false);
        try
        {
            if (!_connection.Completion.IsCompleted) return _connection;

            _logger.LogWarning("backend: the connection was lost; connecting again");
            var handlers = new RpcHandlers { Notification = OnNotification };
            var (connection, welcome) = await _connector.ConnectAsync(handlers, cancel).ConfigureAwait(false);
            _connection = connection;
            _state.Publish(welcome.State, welcome.Info);
            return connection;
        }
        finally
        {
            _connecting.Release();
        }
    }

    private void OnNotification(string method, RpcParams parameters)
    {
        try
        {
            switch (method)
            {
                case BackendProtocol.StateChanged:
                    _state.Publish(parameters.As<PublishedState>());
                    break;
                case BackendProtocol.ScriptFailed:
                    _launch.OnScriptFailed(parameters.As<ScriptFailure>());
                    break;
                case BackendProtocol.HelperSilent:
                    _launch.OnHelperSilent(parameters.As<HelperSilence>());
                    break;
                case BackendProtocol.LaunchSettled:
                    _launch.OnLaunchSettled(parameters.As<LaunchSettled>());
                    break;
                case BackendProtocol.PromptNotTyped:
                    _launch.OnPromptNotTyped(parameters.As<UntypedPrompt>());
                    break;
                case BackendProtocol.MachinesProgress:
                    _machines.OnProgress(parameters.As<MachineProgress>());
                    break;
                case BackendProtocol.MachinesChanged:
                    _machines.OnChanged(parameters.As<MachinesChange>());
                    break;
                case BackendProtocol.FoldersChanged:
                    _folders.OnChanged(parameters.As<FoldersChange>());
                    break;
                case BackendProtocol.MemoryChanged:
                    _memory.OnChanged(parameters.As<MemoryInfo>());
                    break;
                case BackendProtocol.ToolkitChanged:
                    _toolkit.OnChanged(parameters.As<ToolkitInfo>());
                    break;
            }
        }
        catch (RpcException error)
        {
            _logger.LogError(error, "backend: a {Method} notification does not read", method);
        }
    }
}
