using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.commands.uninstall</c>: <see cref="IMachineCommands" />'s UninstallAsync.</summary>
internal sealed class MachineCommandsUninstallEndpoint(IMachineCommands commands) : RpcEndpoint<LaunchCommand>
{
    public override string Method => MachineProtocol.CommandsUninstall;

    protected override Task<LaunchCommand> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return commands.UninstallAsync(parameters.Get<AgentInstall>("install"));
    }
}
