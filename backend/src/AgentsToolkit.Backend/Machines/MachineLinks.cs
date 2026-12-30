using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Launch;
using Microsoft.Extensions.Logging;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     The local backend's links to the stored servers, one <see cref="ServerConnection" /> each (docs/remote-agents/PLAN.md,
///     R4): none until the first client attaches (<see cref="Start" />), then one per server, kept in step with the stored
///     servers (a setup adds one, a clean or a remove closes it with its data, a changed endpoint or build reconnects it),
///     all closed when the backend exits. A desktop's backend only: a server reaches no other machine.
/// </summary>
public sealed class MachineLinks : IAsyncDisposable
{
    /// <summary>The servers' connections in the order they were stored.</summary>
    public IReadOnlyList<ServerConnection> All
    {
        get
        {
            lock (_gate)
            {
                return _order.Select(id => _connections[id]).ToList();
            }
        }
    }

    /// <summary>A connection's state changed, or a server came or went (<c>machines.changed</c>).</summary>
    public event EventHandler? StateChanged;

    /// <summary>What a server publishes changed, or a server with data came or went (<c>state.changed</c>).</summary>
    public event EventHandler? DataChanged;

    /// <summary>A prompt that did not get into its session's input on a server (<c>launch.promptNotTyped</c>).</summary>
    public event EventHandler<UntypedPrompt>? PromptNotTyped;

    private readonly IServerConnector _connector;
    private readonly Dictionary<string, ServerConnection> _connections = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();
    private readonly ILoggerFactory _loggers;
    private readonly List<string> _order = [];
    private readonly AppState _state;
    private readonly TimeProvider _time;
    private bool _disposed;
    private bool _started;

    public MachineLinks(AppState state, IServerConnector connector, TimeProvider time, ILoggerFactory loggers)
    {
        _state = state;
        _connector = connector;
        _time = time;
        _loggers = loggers;
        state.Changed += (_, _) => Sync();
    }

    public async ValueTask DisposeAsync()
    {
        List<ServerConnection> closing;
        lock (_gate)
        {
            _disposed = true;
            closing = [.. _connections.Values];
            _connections.Clear();
            _order.Clear();
        }

        foreach (var connection in closing) await connection.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>The first client attached: every stored server is connected from now on (once).</summary>
    public void Start()
    {
        lock (_gate)
        {
            if (_started || _disposed) return;

            _started = true;
        }

        Sync();
    }

    /// <summary>The server's connection; null for this computer and for a server not stored (or before the start).</summary>
    public ServerConnection? Find(string? machineId)
    {
        if (MachineIds.IsLocal(machineId)) return null;

        lock (_gate)
        {
            return _connections.GetValueOrDefault(machineId!);
        }
    }

    /// <summary>The connections brought in step with the stored servers.</summary>
    private void Sync()
    {
        var servers = _state.Config.Machines.Items.Where(server => server.Endpoint is not null).ToList();
        List<ServerConnection> added = [], removed = [];
        List<(ServerConnection Connection, ServerMachine Server)> changed = [];
        lock (_gate)
        {
            if (!_started || _disposed) return;

            foreach (var gone in _order.Where(id => servers.All(server => server.Id != id)).ToList())
            {
                removed.Add(_connections[gone]);
                _connections.Remove(gone);
            }

            foreach (var server in servers)
                if (_connections.TryGetValue(server.Id, out var known))
                {
                    if (known.Server != server) changed.Add((known, server));
                }
                else
                {
                    var connection = Connect(server);
                    _connections[server.Id] = connection;
                    added.Add(connection);
                }

            _order.Clear();
            _order.AddRange(servers.Select(server => server.Id));
        }

        foreach (var (connection, server) in changed) connection.Update(server);
        foreach (var connection in added) connection.Start();
        foreach (var connection in removed) _ = CloseAsync(connection);
        if (added.Count > 0 || removed.Count > 0) StateChanged?.Invoke(this, EventArgs.Empty);
        if (removed.Count > 0) DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private ServerConnection Connect(ServerMachine server)
    {
        var connection = new ServerConnection(server, _connector, _time, _loggers.CreateLogger<ServerConnection>());
        connection.StateChanged += _ => StateChanged?.Invoke(this, EventArgs.Empty);
        connection.DataChanged += _ =>
        {
            // A forgotten server's last events change nothing here.
            if (Find(server.Id) == connection) DataChanged?.Invoke(this, EventArgs.Empty);
        };
        connection.PromptNotTyped += untyped => PromptNotTyped?.Invoke(this, untyped);
        return connection;
    }

    private async Task CloseAsync(ServerConnection connection)
    {
        try
        {
            await connection.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException or InvalidOperationException)
        {
            _loggers.CreateLogger<MachineLinks>().LogWarning(error, "server {Id}: closing its connection failed",
                connection.Server.Id);
        }
    }
}
