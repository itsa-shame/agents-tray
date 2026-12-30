using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Remote;

internal sealed class RemoteMachineInstallations(RpcConnection machine) : IMachineInstallations
{
    public Task<VersionsSnapshot> SnapshotAsync(CancellationToken cancel)
    {
        return machine.CallAsync<VersionsSnapshot>(MachineProtocol.InstallationsSnapshot, RpcArgs.Empty, cancel);
    }

    public Task<AgentInstalls> ScanAsync(AgentKind agent, CancellationToken cancel)
    {
        return machine.CallAsync<AgentInstalls>(MachineProtocol.InstallationsScan, RpcArgs.Of("agent", agent), cancel);
    }

    public Task<AgentFeed?> CachedFeedAsync(AgentKind agent)
    {
        return machine.CallOptionalAsync<AgentFeed>(MachineProtocol.InstallationsCachedFeed, RpcArgs.Of("agent", agent));
    }

    public Task<AgentFeed> FeedAsync(AgentKind agent, bool refresh, CancellationToken cancel)
    {
        return machine.CallAsync<AgentFeed>(MachineProtocol.InstallationsFeed,
            RpcArgs.Of("agent", agent, "refresh", refresh), cancel);
    }

    public Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(AgentKind agent)
    {
        return machine.CallAsync<IReadOnlyList<InstallMethod>>(MachineProtocol.InstallationsInstallMethods,
            RpcArgs.Of("agent", agent));
    }

    public Task<SwitchPlan> PlanInstallAsync(AgentKind agent, InstallMethod method)
    {
        return machine.CallAsync<SwitchPlan>(MachineProtocol.InstallationsPlanInstall,
            RpcArgs.Of("agent", agent, "method", method));
    }

    public Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version)
    {
        return machine.CallAsync<SwitchPlan>(MachineProtocol.InstallationsPlanSwitch,
            RpcArgs.Of("install", install, "version", version));
    }

    public Task<SwitchPlan> PlanUninstallAsync(AgentInstall install)
    {
        return machine.CallAsync<SwitchPlan>(MachineProtocol.InstallationsPlanUninstall, RpcArgs.Of("install", install));
    }

    public Task<AgentInstalls> SetFreezeAsync(AgentKind agent, bool frozen)
    {
        return machine.CallAsync<AgentInstalls>(MachineProtocol.InstallationsSetFreeze,
            RpcArgs.Of("agent", agent, "frozen", frozen));
    }
}
