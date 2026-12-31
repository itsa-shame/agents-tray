using Traika.Domain.Config;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Settings.Endpoints;

/// <summary><c>settings.setHistoryFolders</c>: <see cref="ISettingsApi" />'s SetHistoryFoldersAsync.</summary>
internal sealed class SettingsSetHistoryFoldersEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetHistoryFolders;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetHistoryFoldersAsync(parameters.Get<HistoryFolders>("folders"));
    }
}
