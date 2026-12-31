using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Settings.Endpoints;

/// <summary><c>settings.pinFolder</c>: <see cref="ISettingsApi" />'s PinFolderAsync.</summary>
internal sealed class SettingsPinFolderEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsPinFolder;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.PinFolderAsync(parameters.Optional<string>("folder"));
    }
}
