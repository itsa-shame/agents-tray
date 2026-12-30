using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Browsers.Endpoints;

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
