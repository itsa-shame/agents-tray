using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;

namespace AgentsTray.Protocol.Api;

/// <summary>
///     The agents' installs (the Installations page): scans, version lists, what a switch, install or uninstall would
///     run, the update freeze. Planning names an install the backend must still find, else
///     <see cref="BackendErrorCode.InvalidArgument" />.
/// </summary>
public interface IInstallationsApi
{
    /// <summary>Every agent's installs and freeze.</summary>
    Task<VersionsSnapshot> SnapshotAsync(CancellationToken cancel = default);

    Task<AgentInstalls> ScanAsync(AgentKind agent, CancellationToken cancel = default);

    /// <summary>The version list as last downloaded (kept on disk), without a download.</summary>
    Task<AgentFeed?> CachedFeedAsync(AgentKind agent);

    /// <summary>The version list, downloaded when the cached one is old or <paramref name="refresh" /> asks.</summary>
    Task<AgentFeed> FeedAsync(AgentKind agent, bool refresh, CancellationToken cancel = default);

    /// <summary>The ways the agent can be installed on this system.</summary>
    Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(AgentKind agent);

    Task<SwitchPlan> PlanInstallAsync(AgentKind agent, InstallMethod method);

    Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version);

    Task<SwitchPlan> PlanUninstallAsync(AgentInstall install);

    /// <summary>Freezes or thaws the agent's own updates; the agent's installs as scanned after the change.</summary>
    Task<AgentInstalls> SetFreezeAsync(AgentKind agent, bool frozen);
}
