using Traika.Domain.Agents;
using Traika.Domain.Config;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.settings.setVersionPref</c>: <see cref="IMachineSettings" />'s SetVersionPrefAsync.</summary>
internal sealed class MachineSettingsSetVersionPrefEndpoint(IMachineSettings settings) : RpcEndpoint
{
    public override string Method => MachineProtocol.SettingsSetVersionPref;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetVersionPrefAsync(parameters.Get<AgentKind>("agent"),
            parameters.Get<AgentVersionPref>("pref"));
    }
}
