using AgentsTray.Backend.Errors;
using AgentsTray.Backend.Machines;
using AgentsTray.Core.Services.Installations;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The installations API over the installation service: scans, plans (which look for the package managers' tools)
///     and the freeze on a thread-pool thread. This computer's installs only: another machine's are refused
///     (<see cref="MachineGuard" />); the version lists are the same for every machine.
/// </summary>
public sealed class InstallationsApi(IInstallationService installations, MachineGuard machines) : IInstallationsApi
{
    public Task<VersionsSnapshot> SnapshotAsync(string? machineId, CancellationToken cancel = default)
    {
        return machines.OnLocal(machineId, () => BackendErrors.OffThread(installations.Snapshot, cancel));
    }

    public Task<AgentInstalls> ScanAsync(string? machineId, AgentKind agent, CancellationToken cancel = default)
    {
        return machines.OnLocal(machineId, () => BackendErrors.OffThread(() => installations.Scan(agent), cancel));
    }

    public Task<AgentFeed?> CachedFeedAsync(AgentKind agent)
    {
        return BackendErrors.OffThread(() => installations.CachedFeed(agent));
    }

    public Task<AgentFeed> FeedAsync(AgentKind agent, bool refresh, CancellationToken cancel = default)
    {
        return BackendErrors.RunAsync(() => Task.Run(() => installations.FeedAsync(agent, refresh, cancel), cancel));
    }

    public Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(string? machineId, AgentKind agent)
    {
        return machines.OnLocal(machineId, () => BackendErrors.OffThread(() => installations.InstallMethods(agent)));
    }

    public Task<SwitchPlan> PlanInstallAsync(string? machineId, AgentKind agent, InstallMethod method)
    {
        return machines.OnLocal(machineId,
            () => BackendErrors.OffThread(() => installations.PlanInstall(agent, method)));
    }

    public Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version)
    {
        return machines.OnLocal(install.MachineId,
            () => BackendErrors.OffThread(() => installations.PlanSwitch(install, version)));
    }

    public Task<SwitchPlan> PlanUninstallAsync(AgentInstall install)
    {
        return machines.OnLocal(install.MachineId,
            () => BackendErrors.OffThread(() => installations.PlanUninstall(install)));
    }

    public Task<AgentInstalls> SetFreezeAsync(string? machineId, AgentKind agent, bool frozen)
    {
        return machines.OnLocal(machineId, () => BackendErrors.OffThread(() =>
        {
            installations.SetFreeze(agent, frozen);
            return installations.Scan(agent);
        }));
    }
}
