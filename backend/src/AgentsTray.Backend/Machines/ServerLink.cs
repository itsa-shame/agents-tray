using AgentsTray.Client;
using AgentsTray.Protocol;
using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     A connection to a server's backend: its API as <see cref="IBackend" /> over an <c>ssh … relay</c> process (a lost
///     one is made again on the next call), and the machine it reaches. Disposing it ends the ssh.
/// </summary>
public sealed class ServerLink : IAsyncDisposable
{
    public ServerMachine Machine { get; }

    /// <summary>The server's backend: what this backend's own clients see of it (R4 merges it into the answers).</summary>
    public IBackend Backend => _backend;

    private readonly RemoteBackend _backend;

    internal ServerLink(ServerMachine machine, RemoteBackend backend)
    {
        Machine = machine;
        _backend = backend;
    }

    public ValueTask DisposeAsync()
    {
        return _backend.DisposeAsync();
    }
}
