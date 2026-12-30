using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Settings.Endpoints;

/// <summary><c>settings.setVersionPref</c>: <see cref="ISettingsApi" />'s SetVersionPrefAsync.</summary>
internal sealed class SettingsSetVersionPrefEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetVersionPref;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetVersionPrefAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"),
            parameters.Get<AgentVersionPref>("pref"));
    }
}
