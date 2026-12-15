using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config.Browsers;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Browsers.Endpoints;

/// <summary><c>browsers.list</c>: <see cref="IBrowsersApi" />'s ListAsync.</summary>
internal sealed class BrowsersListEndpoint(IBrowsersApi browsers) : RpcEndpoint<BrowserInventory>
{
    public override string Method => BackendProtocol.BrowsersList;

    protected override Task<BrowserInventory> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return browsers.ListAsync();
    }
}
