using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     Which machine an id names (protocol 4, docs/protocol/README.md, Machines): this computer, a stored server with its
///     link while it is connected (<see cref="Server" />: its calls go to the server's part), or nothing: a server that
///     is not connected, and an id that names no machine, are refused with
///     <see cref="BackendErrorCode.MachineUnavailable" /> before anything runs.
/// </summary>
/// <param name="links">The servers' links; null where there are none (a server's own backend, a screenshot run).</param>
internal sealed class MachineRouter(Func<StoredMachines> machines, MachineLinks? links)
{
    public static bool IsLocal(string? machineId)
    {
        return MachineIds.IsLocal(machineId);
    }

    /// <summary>Why <paramref name="machineId" /> names no machine here; null for this computer and a stored server.</summary>
    public BackendException? Unknown(string? machineId)
    {
        return IsLocal(machineId) || machines().Find(machineId) is not null
            ? null
            : new BackendException(BackendErrorCode.MachineUnavailable, $"No machine \"{machineId}\" is set up.");
    }

    /// <summary>The server's link while it is connected.</summary>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.MachineUnavailable" />: not connected, or no such server.</exception>
    public ServerLink Connected(string machineId)
    {
        if (Unknown(machineId) is { } unknown) throw unknown;

        return links?.Find(machineId)?.Link
               ?? throw new BackendException(BackendErrorCode.MachineUnavailable,
                   $"The server \"{machines().Find(machineId)?.Name ?? machineId}\" is not connected.");
    }

    /// <summary>The server as a machine, on the link it has now.</summary>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.MachineUnavailable" />: not connected, or no such server.</exception>
    public ServerMachineHost Server(string machineId)
    {
        return new ServerMachineHost(Connected(machineId));
    }
}
