using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Models;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Settings.Endpoints;

/// <summary><c>settings.agentToken</c>: <see cref="ISettingsApi" />'s AgentTokenAsync.</summary>
internal sealed class SettingsAgentTokenEndpoint(ISettingsApi settings) : RpcEndpoint<AgentTokenText>
{
    public override string Method => BackendProtocol.SettingsAgentToken;

    protected override Task<AgentTokenText> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.AgentTokenAsync(parameters.Get<string>("id"));
    }
}
