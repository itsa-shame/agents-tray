using AgentsToolkit.MachineHost;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     A connection to a server's part: the server as a machine (<see cref="IMachineHost" />) over an
///     <c>ssh … relay</c> process, the machine it reaches, and when it ended (<see cref="Closed" />: a lost connection is not made again underneath; the
///     machine's <see cref="ServerConnection" /> makes a new link). Disposing it ends the ssh.
/// </summary>
public sealed class ServerLink : IAsyncDisposable
{
    public ServerMachine Machine { get; }

    /// <summary>The server itself: its own answers, unstamped (it is its own machine), with no time limit.</summary>
    public IMachineHost Host { get; }

    /// <summary>Ends when the connection ends: ssh exited, the server's backend went, or the link was disposed.</summary>
    public Task Closed { get; }

    private readonly IAsyncDisposable _owner;

    /// <param name="owner">What disposing the link ends (the channel over the ssh process).</param>
    public ServerLink(ServerMachine machine, IMachineHost host, Task closed, IAsyncDisposable owner)
    {
        Machine = machine;
        Host = host;
        Closed = closed;
        _owner = owner;
    }

    public ValueTask DisposeAsync()
    {
        return _owner.DisposeAsync();
    }
}
