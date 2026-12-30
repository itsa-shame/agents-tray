using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Browsers.Endpoints;

/// <summary><c>browsers.list</c>: <see cref="IBrowsersApi" />'s ListAsync.</summary>
internal sealed class BrowsersListEndpoint(IBrowsersApi browsers) : RpcEndpoint<BrowserInventory>
{
    public override string Method => BackendProtocol.BrowsersList;

    protected override Task<BrowserInventory> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return browsers.ListAsync();
    }
}
