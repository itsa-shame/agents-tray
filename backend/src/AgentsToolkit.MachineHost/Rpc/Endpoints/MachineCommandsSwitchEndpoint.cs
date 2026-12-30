using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.commands.switch</c>: <see cref="IMachineCommands" />'s SwitchAsync.</summary>
internal sealed class MachineCommandsSwitchEndpoint(IMachineCommands commands) : RpcEndpoint<LaunchCommand>
{
    public override string Method => MachineProtocol.CommandsSwitch;

    protected override Task<LaunchCommand> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return commands.SwitchAsync(parameters.Get<AgentInstall>("install"), parameters.Get<string>("version"));
    }
}
