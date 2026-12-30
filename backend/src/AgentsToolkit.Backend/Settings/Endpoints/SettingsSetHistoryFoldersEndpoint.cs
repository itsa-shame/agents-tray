using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Settings.Endpoints;

/// <summary><c>settings.setHistoryFolders</c>: <see cref="ISettingsApi" />'s SetHistoryFoldersAsync.</summary>
internal sealed class SettingsSetHistoryFoldersEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetHistoryFolders;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetHistoryFoldersAsync(parameters.Get<HistoryFolders>("folders"));
    }
}
