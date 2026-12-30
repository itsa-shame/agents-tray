using AgentsToolkit.Backend.Machines;
using AgentsToolkit.MachineHost;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Backend.Installations;

/// <summary>
///     A server's installs, version lists and freezes are its own: the call goes to its part and the installs come back
///     stamped with the machine. A freeze is written there, where the server's runner and terminals read it.
/// </summary>
internal sealed class ServerMachineInstallations(ServerMachineHost server) : IMachineInstallations
{
    public async Task<VersionsSnapshot> SnapshotAsync(CancellationToken cancel)
    {
        return ServerStamps.Stamp(
            await server.AskAsync((machine, limit) => machine.Installations.SnapshotAsync(limit))
                .ConfigureAwait(false), server.MachineId);
    }

    public async Task<AgentInstalls> ScanAsync(AgentKind agent, CancellationToken cancel)
    {
        return ServerStamps.Stamp(
            await server.AskAsync((machine, limit) => machine.Installations.ScanAsync(agent, limit))
                .ConfigureAwait(false), server.MachineId);
    }

    public Task<AgentFeed?> CachedFeedAsync(AgentKind agent)
    {
        return server.AskAsync((machine, _) => machine.Installations.CachedFeedAsync(agent));
    }

    public Task<AgentFeed> FeedAsync(AgentKind agent, bool refresh, CancellationToken cancel)
    {
        return server.AskAsync((machine, limit) => machine.Installations.FeedAsync(agent, refresh, limit));
    }

    public Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(AgentKind agent)
    {
        return server.AskAsync((machine, _) => machine.Installations.InstallMethodsAsync(agent));
    }

    public Task<SwitchPlan> PlanInstallAsync(AgentKind agent, InstallMethod method)
    {
        return server.AskAsync((machine, _) => machine.Installations.PlanInstallAsync(agent, method));
    }

    public Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version)
    {
        return server.AskAsync((machine, _) =>
            machine.Installations.PlanSwitchAsync(ServerStamps.Unstamp(install), version));
    }

    public Task<SwitchPlan> PlanUninstallAsync(AgentInstall install)
    {
        return server.AskAsync((machine, _) => machine.Installations.PlanUninstallAsync(ServerStamps.Unstamp(install)));
    }

    public async Task<AgentInstalls> SetFreezeAsync(AgentKind agent, bool frozen)
    {
        return ServerStamps.Stamp(
            await server.AskAsync((machine, _) => machine.Installations.SetFreezeAsync(agent, frozen))
                .ConfigureAwait(false), server.MachineId);
    }
}
