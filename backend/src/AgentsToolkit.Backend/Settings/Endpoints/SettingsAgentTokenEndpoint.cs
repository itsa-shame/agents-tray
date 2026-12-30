using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Settings.Endpoints;

/// <summary><c>settings.agentToken</c>: <see cref="ISettingsApi" />'s AgentTokenAsync.</summary>
internal sealed class SettingsAgentTokenEndpoint(ISettingsApi settings) : RpcEndpoint<AgentTokenText>
{
    public override string Method => BackendProtocol.SettingsAgentToken;

    protected override Task<AgentTokenText> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.AgentTokenAsync(parameters.Get<string>("id"));
    }
}
