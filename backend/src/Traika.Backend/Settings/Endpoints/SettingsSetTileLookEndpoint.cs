using Traika.Backend.Rpc;
using Traika.Domain.Config;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Settings.Endpoints;

/// <summary><c>settings.setTileLook</c>: <see cref="ISettingsApi" />'s SetTileLookAsync.</summary>
internal sealed class SettingsSetTileLookEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetTileLook;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetTileLookAsync(MachineParameter.Of(parameters), parameters.Get<string>("id"),
            parameters.Get<TileLook>("look"));
    }
}
