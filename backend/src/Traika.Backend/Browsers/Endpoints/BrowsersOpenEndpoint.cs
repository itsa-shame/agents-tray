using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Domain.Config.Browsers;
using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Browsers.Endpoints;

/// <summary><c>browsers.open</c>: <see cref="IBrowsersApi" />'s OpenAsync.</summary>
internal sealed class BrowsersOpenEndpoint(IBrowsersApi browsers) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.BrowsersOpen;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return browsers.OpenAsync(parameters.Get<BrowserProfile>("profile"));
    }
}
