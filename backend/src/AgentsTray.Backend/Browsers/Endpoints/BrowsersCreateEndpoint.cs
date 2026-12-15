using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config.Browsers;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Browsers.Endpoints;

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
