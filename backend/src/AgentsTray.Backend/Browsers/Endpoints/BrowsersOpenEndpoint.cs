using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config.Browsers;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Browsers.Endpoints;

/// <summary><c>browsers.open</c>: <see cref="IBrowsersApi" />'s OpenAsync.</summary>
internal sealed class BrowsersOpenEndpoint(IBrowsersApi browsers) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.BrowsersOpen;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return browsers.OpenAsync(parameters.Get<BrowserProfile>("profile"));
    }
}
