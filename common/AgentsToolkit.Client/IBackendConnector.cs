using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Client;

/// <summary>
///     How a <see cref="RemoteBackend" /> reaches its backend, each time it connects: the local channel
///     (<see cref="BackendConnector" />), or another one that carries the same protocol (an <c>ssh … relay</c> process to
///     a server's backend).
/// </summary>
public interface IBackendConnector
{
    /// <summary>A connection that said hello, with the backend's welcome.</summary>
    /// <exception cref="BackendException">No backend could be reached, or it is not one this client talks to.</exception>
    Task<(RpcConnection Connection, BackendWelcome Welcome)> ConnectAsync(RpcHandlers handlers,
        CancellationToken cancel = default);
}
