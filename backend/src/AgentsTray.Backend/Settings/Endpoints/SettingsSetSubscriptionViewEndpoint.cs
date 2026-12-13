using AgentsTray.Domain.Config;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Settings.Endpoints;

/// <summary><c>settings.setSubscriptionView</c>: <see cref="ISettingsApi" />'s SetSubscriptionViewAsync.</summary>
internal sealed class SettingsSetSubscriptionViewEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetSubscriptionView;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetSubscriptionViewAsync(parameters.Get<TileMode>("view"));
    }
}
