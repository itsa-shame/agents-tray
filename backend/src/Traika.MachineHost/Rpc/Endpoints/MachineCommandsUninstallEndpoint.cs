using Traika.Domain.Installations;
using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.commands.uninstall</c>: <see cref="IMachineCommands" />'s UninstallAsync.</summary>
internal sealed class MachineCommandsUninstallEndpoint(IMachineCommands commands) : RpcEndpoint<LaunchCommand>
{
    public override string Method => MachineProtocol.CommandsUninstall;

    protected override Task<LaunchCommand> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return commands.UninstallAsync(parameters.Get<AgentInstall>("install"));
    }
}
