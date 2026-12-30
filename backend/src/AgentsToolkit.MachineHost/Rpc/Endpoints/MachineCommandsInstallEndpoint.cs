using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.commands.install</c>: <see cref="IMachineCommands" />'s InstallAsync.</summary>
internal sealed class MachineCommandsInstallEndpoint(IMachineCommands commands) : RpcEndpoint<LaunchCommand>
{
    public override string Method => MachineProtocol.CommandsInstall;

    protected override Task<LaunchCommand> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return commands.InstallAsync(parameters.Get<AgentKind>("agent"), parameters.Get<InstallMethod>("method"));
    }
}
