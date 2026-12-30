using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Protocol.Api;

/// <summary>
///     The agents' installs on a machine (the Installations page; <c>machineId</c>, null = this computer, or the machine
///     the install carries): scans, version lists, what a switch, install or uninstall would run, the update freeze.
///     Planning names an install the backend must still find, else <see cref="BackendErrorCode.InvalidArgument" />. A
///     server's version lists are the ones its backend downloads (a switch there plans with them).
/// </summary>
public interface IInstallationsApi
{
    /// <summary>Every agent's installs and freeze.</summary>
    Task<VersionsSnapshot> SnapshotAsync(string? machineId, CancellationToken cancel = default);

    Task<AgentInstalls> ScanAsync(string? machineId, AgentKind agent, CancellationToken cancel = default);

    /// <summary>The version list as last downloaded (kept on disk), without a download.</summary>
    Task<AgentFeed?> CachedFeedAsync(string? machineId, AgentKind agent);

    /// <summary>The version list, downloaded when the cached one is old or <paramref name="refresh" /> asks.</summary>
    Task<AgentFeed> FeedAsync(string? machineId, AgentKind agent, bool refresh, CancellationToken cancel = default);

    /// <summary>The ways the agent can be installed on the machine's system.</summary>
    Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(string? machineId, AgentKind agent);

    Task<SwitchPlan> PlanInstallAsync(string? machineId, AgentKind agent, InstallMethod method);

    Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version);

    Task<SwitchPlan> PlanUninstallAsync(AgentInstall install);

    /// <summary>Freezes or thaws the agent's own updates; the agent's installs as scanned after the change.</summary>
    Task<AgentInstalls> SetFreezeAsync(string? machineId, AgentKind agent, bool frozen);
}
