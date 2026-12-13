using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.commands.uninstall</c>: <see cref="IMachineCommands" />'s UninstallAsync.</summary>
internal sealed class MachineCommandsUninstallEndpoint(IMachineCommands commands) : RpcEndpoint<LaunchCommand>
{
    public override string Method => MachineProtocol.CommandsUninstall;

    protected override Task<LaunchCommand> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return commands.UninstallAsync(parameters.Get<AgentInstall>("install"));
    }
}
