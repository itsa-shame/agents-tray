using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Client.Api;

internal sealed class RemoteInstallationsApi(RemoteBackend backend) : IInstallationsApi
{
    public Task<VersionsSnapshot> SnapshotAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<VersionsSnapshot>(BackendProtocol.InstallationsSnapshot, null, cancel);
    }

    public Task<AgentInstalls> ScanAsync(AgentKind agent, CancellationToken cancel = default)
    {
        return backend.CallAsync<AgentInstalls>(BackendProtocol.InstallationsScan, new { agent }, cancel);
    }

    public Task<AgentFeed?> CachedFeedAsync(AgentKind agent)
    {
        return backend.CallOptionalAsync<AgentFeed>(BackendProtocol.InstallationsCachedFeed, new { agent });
    }

    public Task<AgentFeed> FeedAsync(AgentKind agent, bool refresh, CancellationToken cancel = default)
    {
        return backend.CallAsync<AgentFeed>(BackendProtocol.InstallationsFeed, new { agent, refresh }, cancel);
    }

    public Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(AgentKind agent)
    {
        return backend.CallAsync<IReadOnlyList<InstallMethod>>(BackendProtocol.InstallationsInstallMethods, new { agent });
    }

    public Task<SwitchPlan> PlanInstallAsync(AgentKind agent, InstallMethod method)
    {
        return backend.CallAsync<SwitchPlan>(BackendProtocol.InstallationsPlanInstall, new { agent, method });
    }

    public Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version)
    {
        return backend.CallAsync<SwitchPlan>(BackendProtocol.InstallationsPlanSwitch, new { install, version });
    }

    public Task<SwitchPlan> PlanUninstallAsync(AgentInstall install)
    {
        return backend.CallAsync<SwitchPlan>(BackendProtocol.InstallationsPlanUninstall, new { install });
    }

    public Task<AgentInstalls> SetFreezeAsync(AgentKind agent, bool frozen)
    {
        return backend.CallAsync<AgentInstalls>(BackendProtocol.InstallationsSetFreeze, new { agent, frozen });
    }
}
