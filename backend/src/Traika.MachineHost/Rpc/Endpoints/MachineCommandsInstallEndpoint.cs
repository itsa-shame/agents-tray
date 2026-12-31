using Traika.Domain.Agents;
using Traika.Domain.Installations;
using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.commands.install</c>: <see cref="IMachineCommands" />'s InstallAsync.</summary>
internal sealed class MachineCommandsInstallEndpoint(IMachineCommands commands) : RpcEndpoint<LaunchCommand>
{
    public override string Method => MachineProtocol.CommandsInstall;

    protected override Task<LaunchCommand> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return commands.InstallAsync(parameters.Get<AgentKind>("agent"), parameters.Get<InstallMethod>("method"));
    }
}
