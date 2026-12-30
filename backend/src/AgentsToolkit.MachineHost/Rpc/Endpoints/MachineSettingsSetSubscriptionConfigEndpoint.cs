using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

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
