using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Domain.Config;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Settings.Endpoints;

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
