using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Domain.Config.Browsers;
using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Browsers.Endpoints;

/// <summary><c>browsers.list</c>: <see cref="IBrowsersApi" />'s ListAsync.</summary>
internal sealed class BrowsersListEndpoint(IBrowsersApi browsers) : RpcEndpoint<BrowserInventory>
{
    public override string Method => BackendProtocol.BrowsersList;

    protected override Task<BrowserInventory> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return browsers.ListAsync();
    }
}
