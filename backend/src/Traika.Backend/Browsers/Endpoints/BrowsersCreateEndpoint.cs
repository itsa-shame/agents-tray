using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Domain.Config.Browsers;
using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Browsers.Endpoints;

/// <summary><c>browsers.create</c>: <see cref="IBrowsersApi" />'s CreateAsync.</summary>
internal sealed class BrowsersCreateEndpoint(IBrowsersApi browsers) : RpcEndpoint<NewBrowserProfile>
{
    public override string Method => BackendProtocol.BrowsersCreate;

    protected override Task<NewBrowserProfile> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return browsers.CreateAsync(parameters.Get<BrowserKind>("browser"), parameters.Get<AgentKind>("agent"),
            parameters.Get<string>("accountId"));
    }
}
