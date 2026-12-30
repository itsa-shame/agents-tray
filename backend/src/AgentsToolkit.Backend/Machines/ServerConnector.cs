using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     The local side of a connection to a server (docs/remote-agents/PLAN.md, Shape): <c>ssh … relay</c> started, hello,
///     protocol and build checked, and the server as a machine over that channel, which does not connect again by
///     itself: the machine's <see cref="ServerConnection" /> watches the link and makes a new one.
/// </summary>
/// <param name="forward">
///     The loopback port a server's relay forwards to this computer's shared memory store (null: none now); asked
///     for every new link.
/// </param>
public sealed class ServerConnector(
    IRemoteService remote,
    ILoggerFactory loggers,
    Func<ServerMachine, RelayForward?>? forward = null) : IServerConnector
{
    /// <inheritdoc />
    /// <exception cref="ArgumentException">The machine is this computer, or has no endpoint.</exception>
    public async Task<ServerLink> ConnectAsync(ServerMachine server, CancellationToken cancel = default)
    {
        _ = remote.TargetOf(server); // refuses this computer and a machine without an endpoint before ssh starts
        var logger = loggers.CreateLogger<ServerConnector>();
        var machine = await new SshRelayConnector(remote, server, logger)
            .ConnectAsync(forward?.Invoke(server), cancel).ConfigureAwait(false);
        return new ServerLink(server, machine, machine.Completion, machine);
    }
}
