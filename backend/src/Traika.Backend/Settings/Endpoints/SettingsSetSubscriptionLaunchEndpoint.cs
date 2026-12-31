using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Settings.Endpoints;

/// <summary><c>settings.setSubscriptionLaunch</c>: <see cref="ISettingsApi" />'s SetSubscriptionLaunchAsync.</summary>
internal sealed class SettingsSetSubscriptionLaunchEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetSubscriptionLaunch;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetSubscriptionLaunchAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"),
            parameters.Get<string>("accountId"), parameters.Optional<string>("appId"));
    }
}
