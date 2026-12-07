using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

using AgentsTray.Protocol.Rpc;
namespace AgentsTray.Client.Api;

internal sealed class RemoteInstallationsApi(RemoteBackend backend) : IInstallationsApi
{
    public Task<VersionsSnapshot> SnapshotAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<VersionsSnapshot>(BackendProtocol.InstallationsSnapshot, null, cancel);
    }

    public Task<AgentInstalls> ScanAsync(AgentKind agent, CancellationToken cancel = default)
    {
        return backend.CallAsync<AgentInstalls>(BackendProtocol.InstallationsScan, RpcArgs.Of("agent", agent), cancel);
    }

    public Task<AgentFeed?> CachedFeedAsync(AgentKind agent)
    {
        return backend.CallOptionalAsync<AgentFeed>(BackendProtocol.InstallationsCachedFeed, RpcArgs.Of("agent", agent));
    }

    public Task<AgentFeed> FeedAsync(AgentKind agent, bool refresh, CancellationToken cancel = default)
    {
        return backend.CallAsync<AgentFeed>(BackendProtocol.InstallationsFeed, RpcArgs.Of("agent", agent, "refresh", refresh), cancel);
    }

    public Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(AgentKind agent)
    {
        return backend.CallAsync<IReadOnlyList<InstallMethod>>(BackendProtocol.InstallationsInstallMethods, RpcArgs.Of("agent", agent));
    }

    public Task<SwitchPlan> PlanInstallAsync(AgentKind agent, InstallMethod method)
    {
        return backend.CallAsync<SwitchPlan>(BackendProtocol.InstallationsPlanInstall, RpcArgs.Of("agent", agent, "method", method));
    }

    public Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version)
    {
        return backend.CallAsync<SwitchPlan>(BackendProtocol.InstallationsPlanSwitch, RpcArgs.Of("install", install, "version", version));
    }

    public Task<SwitchPlan> PlanUninstallAsync(AgentInstall install)
    {
        return backend.CallAsync<SwitchPlan>(BackendProtocol.InstallationsPlanUninstall, RpcArgs.Of("install", install));
    }

    public Task<AgentInstalls> SetFreezeAsync(AgentKind agent, bool frozen)
    {
        return backend.CallAsync<AgentInstalls>(BackendProtocol.InstallationsSetFreeze, RpcArgs.Of("agent", agent, "frozen", frozen));
    }
}
