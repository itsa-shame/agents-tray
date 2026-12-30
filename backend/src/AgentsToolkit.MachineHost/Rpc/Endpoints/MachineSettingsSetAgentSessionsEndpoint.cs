using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.settings.setAgentSessions</c>: <see cref="IMachineSettings" />'s SetAgentSessionsAsync.</summary>
internal sealed class MachineSettingsSetAgentSessionsEndpoint(IMachineSettings settings) : RpcEndpoint
{
    public override string Method => MachineProtocol.SettingsSetAgentSessions;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetAgentSessionsAsync(parameters.Get<AgentSessions>("allowed"));
    }
}
