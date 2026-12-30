using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Settings.Endpoints;

/// <summary><c>settings.setSubscriptionView</c>: <see cref="ISettingsApi" />'s SetSubscriptionViewAsync.</summary>
internal sealed class SettingsSetSubscriptionViewEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetSubscriptionView;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetSubscriptionViewAsync(parameters.Get<TileMode>("view"));
    }
}
