using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Remote;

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
}
