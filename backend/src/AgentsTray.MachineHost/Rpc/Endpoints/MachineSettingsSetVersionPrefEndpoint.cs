using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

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
