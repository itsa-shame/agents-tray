using AgentsTray.Client;
using AgentsTray.Core.Services.Remote;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;
using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     The local side of a connection to a server (docs/remote-agents/PLAN.md, Shape): <c>ssh … relay</c> started, hello,
///     protocol and build checked, and the server's backend API over that channel through the C# client. Nothing routes
///     to it yet: <see cref="MachineGuard" /> still refuses every other machine (R4 merges a server's data).
/// </summary>
public sealed class ServerConnector(IRemoteService remote, ILoggerFactory loggers)
{
    /// <exception cref="BackendException">
    ///     <see cref="BackendErrorCode.MachineUnavailable" />, with a <see cref="ServerConnectException" /> inside that says
    ///     why (<see cref="ServerConnectException.Of" />).
    /// </exception>
    /// <exception cref="ArgumentException">The machine is this computer, or has no endpoint.</exception>
    public async Task<ServerLink> ConnectAsync(ServerMachine server, CancellationToken cancel = default)
    {
        _ = remote.TargetOf(server); // refuses this computer and a machine without an endpoint before ssh starts
        var logger = loggers.CreateLogger<ServerConnector>();
        var backend = await RemoteBackend.ConnectAsync(new SshRelayConnector(remote, server, logger), logger, cancel)
            .ConfigureAwait(false);
        return new ServerLink(server, backend);
    }
}
