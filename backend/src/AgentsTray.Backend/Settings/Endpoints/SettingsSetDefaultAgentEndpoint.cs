using AgentsTray.Domain.Agents;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Settings.Endpoints;

/// <summary><c>settings.setDefaultAgent</c>: <see cref="ISettingsApi" />'s SetDefaultAgentAsync.</summary>
internal sealed class SettingsSetDefaultAgentEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetDefaultAgent;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetDefaultAgentAsync(parameters.Get<AgentKind>("agent"));
    }
}
