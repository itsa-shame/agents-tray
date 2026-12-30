using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;

using AgentsToolkit.Protocol.Rpc;
namespace AgentsToolkit.Client.Api;

internal sealed class RemoteInstallationsApi(RemoteBackend backend) : IInstallationsApi
{
    public Task<VersionsSnapshot> SnapshotAsync(string? machineId, CancellationToken cancel = default)
    {
        return backend.CallAsync<VersionsSnapshot>(BackendProtocol.InstallationsSnapshot,
            RpcArgs.Of("machineId", machineId), cancel);
    }

    public Task<AgentInstalls> ScanAsync(string? machineId, AgentKind agent, CancellationToken cancel = default)
    {
        return backend.CallAsync<AgentInstalls>(BackendProtocol.InstallationsScan,
            RpcArgs.Of("machineId", machineId, "agent", agent), cancel);
    }

    public Task<AgentFeed?> CachedFeedAsync(string? machineId, AgentKind agent)
    {
        return backend.CallOptionalAsync<AgentFeed>(BackendProtocol.InstallationsCachedFeed,
            RpcArgs.Of("machineId", machineId, "agent", agent));
    }

    public Task<AgentFeed> FeedAsync(string? machineId, AgentKind agent, bool refresh, CancellationToken cancel = default)
    {
        return backend.CallAsync<AgentFeed>(BackendProtocol.InstallationsFeed,
            RpcArgs.Of("machineId", machineId, "agent", agent, "refresh", refresh), cancel);
    }

    public Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(string? machineId, AgentKind agent)
    {
        return backend.CallAsync<IReadOnlyList<InstallMethod>>(BackendProtocol.InstallationsInstallMethods,
            RpcArgs.Of("machineId", machineId, "agent", agent));
    }

    public Task<SwitchPlan> PlanInstallAsync(string? machineId, AgentKind agent, InstallMethod method)
    {
        return backend.CallAsync<SwitchPlan>(BackendProtocol.InstallationsPlanInstall,
            RpcArgs.Of("machineId", machineId, "agent", agent, "method", method));
    }

    public Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version)
    {
        return backend.CallAsync<SwitchPlan>(BackendProtocol.InstallationsPlanSwitch, RpcArgs.Of("install", install, "version", version));
    }

    public Task<SwitchPlan> PlanUninstallAsync(AgentInstall install)
    {
        return backend.CallAsync<SwitchPlan>(BackendProtocol.InstallationsPlanUninstall, RpcArgs.Of("install", install));
    }

    public Task<AgentInstalls> SetFreezeAsync(string? machineId, AgentKind agent, bool frozen)
    {
        return backend.CallAsync<AgentInstalls>(BackendProtocol.InstallationsSetFreeze,
            RpcArgs.Of("machineId", machineId, "agent", agent, "frozen", frozen));
    }
}
