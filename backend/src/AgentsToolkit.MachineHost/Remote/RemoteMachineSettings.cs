using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Remote;

internal sealed class RemoteMachineSettings(RpcConnection machine) : IMachineSettings
{
    public Task SetSubscriptionConfigAsync(AgentKind agent, string accountId, string? choice)
    {
        return machine.CallAsync(MachineProtocol.SettingsSetSubscriptionConfig,
            RpcArgs.Of("agent", agent, "accountId", accountId, "choice", choice));
    }

    public Task SetVersionPrefAsync(AgentKind agent, AgentVersionPref pref)
    {
        return machine.CallAsync(MachineProtocol.SettingsSetVersionPref, RpcArgs.Of("agent", agent, "pref", pref));
    }

    public Task SetAgentSessionsAsync(AgentSessions allowed)
    {
        return machine.CallAsync(MachineProtocol.SettingsSetAgentSessions, RpcArgs.Of("allowed", allowed));
    }
}
