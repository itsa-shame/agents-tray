using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Browsers.Endpoints;

/// <summary><c>browsers.open</c>: <see cref="IBrowsersApi" />'s OpenAsync.</summary>
internal sealed class BrowsersOpenEndpoint(IBrowsersApi browsers) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.BrowsersOpen;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return browsers.OpenAsync(parameters.Get<BrowserProfile>("profile"));
    }
}
