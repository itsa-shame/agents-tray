using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Settings.Endpoints;

/// <summary><c>settings.showAllTiles</c>: <see cref="ISettingsApi" />'s ShowAllTilesAsync.</summary>
internal sealed class SettingsShowAllTilesEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsShowAllTiles;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.ShowAllTilesAsync();
    }
}
