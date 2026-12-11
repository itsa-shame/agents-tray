using AgentsTray.Client;
using AgentsTray.Core.Services.Remote;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;
using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     The local side of a connection to a server (docs/remote-agents/PLAN.md, Shape): <c>ssh … relay</c> started, hello,
///     protocol and build checked, and the server's backend API over that channel through the C# client, which does not
///     connect again by itself: the machine's <see cref="ServerConnection" /> watches the link and makes a new one.
/// </summary>
public sealed class ServerConnector(IRemoteService remote, ILoggerFactory loggers) : IServerConnector
{
    /// <inheritdoc />
    /// <exception cref="ArgumentException">The machine is this computer, or has no endpoint.</exception>
    public async Task<ServerLink> ConnectAsync(ServerMachine server, CancellationToken cancel = default)
    {
        _ = remote.TargetOf(server); // refuses this computer and a machine without an endpoint before ssh starts
        var logger = loggers.CreateLogger<ServerConnector>();
        var backend = await RemoteBackend.ConnectAsync(new SshRelayConnector(remote, server, logger), logger, cancel,
            false).ConfigureAwait(false);
        return new ServerLink(server, backend, backend.Completion, backend);
    }
}
