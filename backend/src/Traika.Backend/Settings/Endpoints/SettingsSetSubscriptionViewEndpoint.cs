using Traika.Domain.Config;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Settings.Endpoints;

/// <summary><c>settings.setSubscriptionView</c>: <see cref="ISettingsApi" />'s SetSubscriptionViewAsync.</summary>
internal sealed class SettingsSetSubscriptionViewEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetSubscriptionView;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetSubscriptionViewAsync(parameters.Get<TileMode>("view"));
    }
}
