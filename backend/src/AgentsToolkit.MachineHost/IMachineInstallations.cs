using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.MachineHost;

/// <summary>A machine's installs of the agents' CLIs: scans, version lists, plans and the update freeze.</summary>
public interface IMachineInstallations
{
    Task<VersionsSnapshot> SnapshotAsync(CancellationToken cancel);

    Task<AgentInstalls> ScanAsync(AgentKind agent, CancellationToken cancel);

    Task<AgentFeed?> CachedFeedAsync(AgentKind agent);

    Task<AgentFeed> FeedAsync(AgentKind agent, bool refresh, CancellationToken cancel);

    Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(AgentKind agent);

    Task<SwitchPlan> PlanInstallAsync(AgentKind agent, InstallMethod method);

    Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version);

    Task<SwitchPlan> PlanUninstallAsync(AgentInstall install);

    /// <summary>The freeze set, then the agent's installs as they stand with it.</summary>
    Task<AgentInstalls> SetFreezeAsync(AgentKind agent, bool frozen);
}
