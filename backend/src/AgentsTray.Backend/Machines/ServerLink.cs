using AgentsTray.Protocol;
using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     A connection to a server's backend: its API as <see cref="IBackend" /> over an <c>ssh … relay</c> process, the
///     machine it reaches, and when it ended (<see cref="Closed" />: a lost connection is not made again underneath; the
///     machine's <see cref="ServerConnection" /> makes a new link). Disposing it ends the ssh.
/// </summary>
public sealed class ServerLink : IAsyncDisposable
{
    public ServerMachine Machine { get; }

    /// <summary>The server's backend: its own answers, unstamped (this computer is its machine).</summary>
    public IBackend Backend { get; }

    /// <summary>Ends when the connection ends: ssh exited, the server's backend went, or the link was disposed.</summary>
    public Task Closed { get; }

    private readonly IAsyncDisposable _owner;

    /// <param name="owner">What disposing the link ends (the client over the ssh process).</param>
    public ServerLink(ServerMachine machine, IBackend backend, Task closed, IAsyncDisposable owner)
    {
        Machine = machine;
        Backend = backend;
        Closed = closed;
        _owner = owner;
    }

    public ValueTask DisposeAsync()
    {
        return _owner.DisposeAsync();
    }
}
