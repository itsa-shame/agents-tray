using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Settings.Endpoints;

/// <summary><c>settings.setHiddenFolders</c>: <see cref="ISettingsApi" />'s SetHiddenFoldersAsync.</summary>
internal sealed class SettingsSetHiddenFoldersEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetHiddenFolders;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetHiddenFoldersAsync(parameters.Get<HiddenFolders>("folders"));
    }
}
