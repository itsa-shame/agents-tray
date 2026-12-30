using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.Core.Services.Installations;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>
///     This computer's installs over the installation service: scans, plans (which look for the package managers'
///     tools) and the freeze on a thread-pool thread.
/// </summary>
public sealed class LocalMachineInstallations(IInstallationService installations) : IMachineInstallations
{
    public Task<VersionsSnapshot> SnapshotAsync(CancellationToken cancel)
    {
        return BackendErrors.OffThread(installations.Snapshot, cancel);
    }

    public Task<AgentInstalls> ScanAsync(AgentKind agent, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() => installations.Scan(agent), cancel);
    }

    public Task<AgentFeed?> CachedFeedAsync(AgentKind agent)
    {
        return BackendErrors.OffThread(() => installations.CachedFeed(agent));
    }

    public Task<AgentFeed> FeedAsync(AgentKind agent, bool refresh, CancellationToken cancel)
    {
        return BackendErrors.RunAsync(() => Task.Run(() => installations.FeedAsync(agent, refresh, cancel), cancel));
    }

    public Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(AgentKind agent)
    {
        return BackendErrors.OffThread(() => installations.InstallMethods(agent));
    }

    public Task<SwitchPlan> PlanInstallAsync(AgentKind agent, InstallMethod method)
    {
        return BackendErrors.OffThread(() => installations.PlanInstall(agent, method));
    }

    public Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version)
    {
        return BackendErrors.OffThread(() => installations.PlanSwitch(install, version));
    }

    public Task<SwitchPlan> PlanUninstallAsync(AgentInstall install)
    {
        return BackendErrors.OffThread(() => installations.PlanUninstall(install));
    }

    public Task<AgentInstalls> SetFreezeAsync(AgentKind agent, bool frozen)
    {
        return BackendErrors.OffThread(() =>
        {
            installations.SetFreeze(agent, frozen);
            return installations.Scan(agent);
        });
    }
}
