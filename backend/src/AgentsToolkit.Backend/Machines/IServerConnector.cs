using AgentsToolkit.Protocol;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Machines;

/// <summary>How the local backend reaches a server's backend (<see cref="ServerConnector" />: <c>ssh … relay</c>).</summary>
public interface IServerConnector
{
    /// <exception cref="BackendException">
    ///     <see cref="BackendErrorCode.MachineUnavailable" />, with a <see cref="ServerConnectException" /> inside that says
    ///     why (<see cref="ServerConnectException.Of" />).
    /// </exception>
    Task<ServerLink> ConnectAsync(ServerMachine server, CancellationToken cancel = default);
}
