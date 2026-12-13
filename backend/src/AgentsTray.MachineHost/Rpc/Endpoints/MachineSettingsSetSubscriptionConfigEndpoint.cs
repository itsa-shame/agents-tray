using AgentsTray.Domain.Agents;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary>
///     <c>machine.settings.setSubscriptionConfig</c>: <see cref="IMachineSettings" />'s SetSubscriptionConfigAsync.
/// </summary>
internal sealed class MachineSettingsSetSubscriptionConfigEndpoint(IMachineSettings settings) : RpcEndpoint
{
    public override string Method => MachineProtocol.SettingsSetSubscriptionConfig;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetSubscriptionConfigAsync(parameters.Get<AgentKind>("agent"),
            parameters.Get<string>("accountId"), parameters.Optional<string>("choice"));
    }
}
