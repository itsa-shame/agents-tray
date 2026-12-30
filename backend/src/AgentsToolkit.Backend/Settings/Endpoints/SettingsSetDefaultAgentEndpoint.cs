using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Settings.Endpoints;

/// <summary><c>settings.setDefaultAgent</c>: <see cref="ISettingsApi" />'s SetDefaultAgentAsync.</summary>
internal sealed class SettingsSetDefaultAgentEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetDefaultAgent;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetDefaultAgentAsync(parameters.Get<AgentKind>("agent"));
    }
}
