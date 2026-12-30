using AgentsToolkit.Backend.Machines;
using AgentsToolkit.MachineHost;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol.Api;

namespace AgentsToolkit.Backend.Installations;

/// <summary>
///     The installations API: each call is the named machine's (<see cref="IMachineInstallations" />): this computer's
///     over the installation service, a server's installs, version lists and freezes through its part.
/// </summary>
internal sealed class InstallationsApi(MachineHosts hosts) : IInstallationsApi
{
    public Task<VersionsSnapshot> SnapshotAsync(string? machineId, CancellationToken cancel = default)
    {
        return hosts.Installations(machineId).SnapshotAsync(cancel);
    }

    public Task<AgentInstalls> ScanAsync(string? machineId, AgentKind agent, CancellationToken cancel = default)
    {
        return hosts.Installations(machineId).ScanAsync(agent, cancel);
    }

    public Task<AgentFeed?> CachedFeedAsync(string? machineId, AgentKind agent)
    {
        return hosts.Installations(machineId).CachedFeedAsync(agent);
    }

    public Task<AgentFeed> FeedAsync(string? machineId, AgentKind agent, bool refresh,
        CancellationToken cancel = default)
    {
        return hosts.Installations(machineId).FeedAsync(agent, refresh, cancel);
    }

    public Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(string? machineId, AgentKind agent)
    {
        return hosts.Installations(machineId).InstallMethodsAsync(agent);
    }

    public Task<SwitchPlan> PlanInstallAsync(string? machineId, AgentKind agent, InstallMethod method)
    {
        return hosts.Installations(machineId).PlanInstallAsync(agent, method);
    }

    public Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version)
    {
        return hosts.Installations(install.MachineId).PlanSwitchAsync(install, version);
    }

    public Task<SwitchPlan> PlanUninstallAsync(AgentInstall install)
    {
        return hosts.Installations(install.MachineId).PlanUninstallAsync(install);
    }

    public Task<AgentInstalls> SetFreezeAsync(string? machineId, AgentKind agent, bool frozen)
    {
        return hosts.Installations(machineId).SetFreezeAsync(agent, frozen);
    }
}
