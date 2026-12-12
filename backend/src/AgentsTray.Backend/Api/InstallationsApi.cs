using AgentsTray.Backend.Errors;
using AgentsTray.Backend.Machines;
using AgentsTray.Core.Services.Installations;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The installations API over the installation service: scans, plans (which look for the package managers' tools)
///     and the freeze on a thread-pool thread. A server's installs, version lists and freezes are its backend's
///     (<see cref="MachineRouter" />): the call goes there and the installs come back stamped with the machine.
/// </summary>
public sealed class InstallationsApi(IInstallationService installations, MachineRouter router) : IInstallationsApi
{
    public Task<VersionsSnapshot> SnapshotAsync(string? machineId, CancellationToken cancel = default)
    {
        return router.Route(machineId, () => BackendErrors.OffThread(installations.Snapshot, cancel),
            async (server, limit) => ServerStamps.Stamp(await server.Installations.SnapshotAsync(null, limit),
                machineId!));
    }

    public Task<AgentInstalls> ScanAsync(string? machineId, AgentKind agent, CancellationToken cancel = default)
    {
        return router.Route(machineId, () => BackendErrors.OffThread(() => installations.Scan(agent), cancel),
            async (server, limit) => ServerStamps.Stamp(await server.Installations.ScanAsync(null, agent, limit),
                machineId!));
    }

    public Task<AgentFeed?> CachedFeedAsync(string? machineId, AgentKind agent)
    {
        return router.Route(machineId, () => BackendErrors.OffThread(() => installations.CachedFeed(agent)),
            (server, _) => server.Installations.CachedFeedAsync(null, agent));
    }

    public Task<AgentFeed> FeedAsync(string? machineId, AgentKind agent, bool refresh,
        CancellationToken cancel = default)
    {
        return router.Route(machineId,
            () => BackendErrors.RunAsync(() => Task.Run(() => installations.FeedAsync(agent, refresh, cancel), cancel)),
            (server, limit) => server.Installations.FeedAsync(null, agent, refresh, limit));
    }

    public Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(string? machineId, AgentKind agent)
    {
        return router.Route(machineId, () => BackendErrors.OffThread(() => installations.InstallMethods(agent)),
            (server, _) => server.Installations.InstallMethodsAsync(null, agent));
    }

    public Task<SwitchPlan> PlanInstallAsync(string? machineId, AgentKind agent, InstallMethod method)
    {
        return router.Route(machineId,
            () => BackendErrors.OffThread(() => installations.PlanInstall(agent, method)),
            (server, _) => server.Installations.PlanInstallAsync(null, agent, method));
    }

    public Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version)
    {
        return router.Route(install.MachineId,
            () => BackendErrors.OffThread(() => installations.PlanSwitch(install, version)),
            (server, _) => server.Installations.PlanSwitchAsync(ServerStamps.Unstamp(install), version));
    }

    public Task<SwitchPlan> PlanUninstallAsync(AgentInstall install)
    {
        return router.Route(install.MachineId,
            () => BackendErrors.OffThread(() => installations.PlanUninstall(install)),
            (server, _) => server.Installations.PlanUninstallAsync(ServerStamps.Unstamp(install)));
    }

    /// <summary>A server's freeze is written there by its backend, where its runner and its terminals read it.</summary>
    public Task<AgentInstalls> SetFreezeAsync(string? machineId, AgentKind agent, bool frozen)
    {
        return router.Route(machineId, () => BackendErrors.OffThread(() =>
        {
            installations.SetFreeze(agent, frozen);
            return installations.Scan(agent);
        }), async (server, _) => ServerStamps.Stamp(await server.Installations.SetFreezeAsync(null, agent, frozen),
            machineId!));
    }
}
