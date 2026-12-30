using AgentsToolkit.MachineHost;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     The machine a call names (null or <c>local</c> = this computer), part by part: this computer's own
///     (<see cref="Local" />), or a stored server's while its link is up (<see cref="ServerMachineHost" />). Nothing
///     meant for a server is ever done here.
/// </summary>
/// <exception cref="BackendException">
///     From every part: <see cref="BackendErrorCode.MachineUnavailable" /> when the id names no machine, or its server is
///     not connected.
/// </exception>
internal sealed class MachineHosts(IMachineHost local, MachineRouter router)
{
    /// <summary>This computer.</summary>
    public IMachineHost Local => local;

    public IMachineSubscriptions Subscriptions(string? machineId)
    {
        return MachineRouter.IsLocal(machineId) ? local.Subscriptions : router.Server(machineId!).Subscriptions;
    }

    public IMachineInstallations Installations(string? machineId)
    {
        return MachineRouter.IsLocal(machineId) ? local.Installations : router.Server(machineId!).Installations;
    }

    public IMachineSettings Settings(string? machineId)
    {
        return MachineRouter.IsLocal(machineId) ? local.Settings : router.Server(machineId!).Settings;
    }

    public IMachineLaunches Launches(string? machineId)
    {
        return MachineRouter.IsLocal(machineId) ? local.Launches : router.Server(machineId!).Launches;
    }

    public IMachineSessions Sessions(string? machineId)
    {
        return MachineRouter.IsLocal(machineId) ? local.Sessions : router.Server(machineId!).Sessions;
    }
}
